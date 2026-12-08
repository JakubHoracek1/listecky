# Generates src/Listecky/Assets/app.ico (a sticky note with a red pushpin).
Add-Type -AssemblyName System.Drawing

function New-NotePng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $s = $size / 256.0
    $g.ScaleTransform($s, $s)

    # soft shadow
    foreach ($i in 1..6) {
        $shadow = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(14, 40, 20, 0))
        $g.FillRectangle($shadow, 26 - $i, 40 - $i, 208 + 2 * $i, 206 + 2 * $i)
    }

    # paper with a curled corner
    $paper = New-Object System.Drawing.Drawing2D.GraphicsPath
    $paper.AddLine(24, 34, 232, 34)
    $paper.AddLine(232, 34, 232, 190)
    $paper.AddBezier(232, 190, 230, 216, 212, 236, 184, 240)
    $paper.AddLine(184, 240, 24, 240)
    $paper.CloseFigure()
    $rect = New-Object System.Drawing.Rectangle 24, 34, 208, 206
    $yellow = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(255, 246, 184)), ([System.Drawing.Color]::FromArgb(255, 221, 102)), 60.0
    $g.FillPath($yellow, $paper)

    $curl = New-Object System.Drawing.Drawing2D.GraphicsPath
    $curl.AddBezier(232, 190, 230, 216, 212, 236, 184, 240)
    $curl.AddBezier(184, 240, 196, 228, 198, 214, 196, 198)
    $curl.AddBezier(196, 198, 210, 202, 224, 199, 232, 190)
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 249, 214))), $curl)

    # handwritten lines
    $ink = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(120, 90, 60, 20)), 11
    $ink.StartCap = 'Round'; $ink.EndCap = 'Round'
    $g.DrawLine($ink, 60, 116, 194, 112)
    $g.DrawLine($ink, 60, 150, 178, 148)
    $g.DrawLine($ink, 60, 184, 142, 182)

    # pushpin
    $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(70, 60, 30, 0))), 112, 36, 70, 62)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(150, 24, 18))), 92, 14, 72, 72)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(222, 58, 46))), 100, 18, 56, 56)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(210, 255, 210, 205))), 110, 26, 18, 14)

    $stream = New-Object System.IO.MemoryStream
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    , $stream.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($size in $sizes) { , (New-NotePng $size) }

$target = Join-Path $PSScriptRoot '..\src\Listecky\Assets\app.ico'
$writer = New-Object System.IO.BinaryWriter ([System.IO.File]::Create($target))
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = [byte]($sizes[$i] % 256)   # 0 means 256
    $writer.Write($dimension); $writer.Write($dimension)
    $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write([byte[]]$image) }
$writer.Close()
"Written $target"
