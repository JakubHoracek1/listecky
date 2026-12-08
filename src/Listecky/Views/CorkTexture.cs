using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Listecky.Views;

/// <summary>Vygeneruje dlaždici s texturou korku, takže aplikace nepotřebuje obrázek.</summary>
internal static class CorkTexture
{
    private const int Size = 256;

    public static Brush Create()
    {
        var random = new Random(7); // pevný seed = stejná nástěnka při každém spuštění
        var pixels = new byte[Size * Size * 4];

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                SetPixel(pixels, x, y, random.Next(-7, 8));
            }
        }

        // Zrnka korku; na okrajích přetékají na druhou stranu, aby dlaždice navazovaly.
        for (var i = 0; i < 1100; i++)
        {
            var (cx, cy) = (random.Next(Size), random.Next(Size));
            var radius = random.Next(1, 4);
            var shade = random.Next(2) == 0 ? random.Next(-28, -8) : random.Next(6, 20);

            for (var dy = -radius; dy <= radius; dy++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        SetPixel(pixels, (cx + dx + Size) % Size, (cy + dy + Size) % Size, shade);
                    }
                }
            }
        }

        var bitmap = BitmapSource.Create(Size, Size, 96, 96, PixelFormats.Bgra32, null, pixels, Size * 4);
        var brush = new ImageBrush(bitmap)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, Size, Size),
            ViewportUnits = BrushMappingMode.Absolute
        };
        brush.Freeze();
        return brush;
    }

    private static void SetPixel(byte[] pixels, int x, int y, int shade)
    {
        var offset = (y * Size + x) * 4;
        pixels[offset] = (byte)Math.Clamp(98 + shade, 0, 255);      // B
        pixels[offset + 1] = (byte)Math.Clamp(146 + shade, 0, 255); // G
        pixels[offset + 2] = (byte)Math.Clamp(190 + shade, 0, 255); // R
        pixels[offset + 3] = 255;
    }
}
