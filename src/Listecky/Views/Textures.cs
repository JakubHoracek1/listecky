using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Listecky.Views;

/// <summary>
/// Textury korku, dřeva a papíru generované kódem, takže aplikace nepotřebuje obrázky.
/// Pevný seed zajišťuje stejný vzhled při každém spuštění.
/// </summary>
public static class Textures
{
    public static Brush Cork { get; } = CreateCork(512);

    public static Brush Wood { get; } = CreateWood(512);

    public static Brush PaperGrain { get; } = CreatePaperGrain(192);

    private static Brush CreateCork(int size)
    {
        var random = new Random(7);
        var canvas = new Canvas(size);
        var broad = new ValueNoise(random, 8);
        var fine = new ValueNoise(random, 64);

        canvas.Fill((x, y) =>
        {
            var light = (broad.At(x, y, size) - 0.5) * 22 + (fine.At(x, y, size) - 0.5) * 24 + random.Next(-6, 7);
            return Color.FromRgb(Clamp(188 + light), Clamp(142 + light), Clamp(94 + light * 0.8));
        });

        // Zrna korku: protáhlé, různě natočené úlomky v několika odstínech.
        Color[] grains =
        [
            Color.FromRgb(128, 84, 48), Color.FromRgb(150, 104, 62), Color.FromRgb(214, 172, 120),
            Color.FromRgb(230, 194, 144), Color.FromRgb(96, 62, 36)
        ];
        for (var i = 0; i < 5200; i++)
        {
            var color = grains[random.Next(grains.Length)];
            var longRadius = 1 + random.NextDouble() * random.NextDouble() * 5;
            canvas.Ellipse(
                random.Next(size), random.Next(size),
                longRadius, longRadius * (0.35 + random.NextDouble() * 0.4),
                random.NextDouble() * Math.PI,
                color, 0.25 + random.NextDouble() * 0.45);
        }

        return canvas.ToBrush();
    }

    private static Brush CreateWood(int size)
    {
        var random = new Random(11);
        var canvas = new Canvas(size);
        var warp = new ValueNoise(random, 4);
        var streaks = new ValueNoise(random, 128);

        canvas.Fill((x, y) =>
        {
            // Letokruhy: vodorovné pruhy zvlněné šumem.
            var wave = y + warp.At(x, y, size) * 70;
            var rings = Math.Sin(wave * Math.PI * 2 * 14 / size);
            var grain = (streaks.At(x / 12, y, size) - 0.5) * 34;
            var light = rings * 9 + grain + random.Next(-4, 5);
            return Color.FromRgb(Clamp(132 + light), Clamp(84 + light * 0.8), Clamp(48 + light * 0.6));
        });

        return canvas.ToBrush();
    }

    private static Brush CreatePaperGrain(int size)
    {
        var random = new Random(3);
        var canvas = new Canvas(size);

        // Téměř průhledné zrno, které se pokládá přes barvu papíru.
        canvas.Fill((_, _) => random.Next(2) == 0
            ? Color.FromArgb((byte)random.Next(14), 255, 255, 255)
            : Color.FromArgb((byte)random.Next(10), 90, 70, 40));

        return canvas.ToBrush();
    }

    private static byte Clamp(double value) => (byte)Math.Clamp(value, 0, 255);

    /// <summary>Hladký šum, který na okrajích dlaždice plynule navazuje.</summary>
    private sealed class ValueNoise
    {
        private readonly double[,] _values;
        private readonly int _cells;

        public ValueNoise(Random random, int cells)
        {
            _cells = cells;
            _values = new double[cells, cells];
            for (var x = 0; x < cells; x++)
            {
                for (var y = 0; y < cells; y++)
                {
                    _values[x, y] = random.NextDouble();
                }
            }
        }

        public double At(double x, double y, int size)
        {
            var gx = x / size * _cells;
            var gy = y / size * _cells;
            var (x0, y0) = ((int)gx % _cells, (int)gy % _cells);
            var (x1, y1) = ((x0 + 1) % _cells, (y0 + 1) % _cells);
            var (tx, ty) = (Smooth(gx - Math.Floor(gx)), Smooth(gy - Math.Floor(gy)));

            var top = _values[x0, y0] + (_values[x1, y0] - _values[x0, y0]) * tx;
            var bottom = _values[x0, y1] + (_values[x1, y1] - _values[x0, y1]) * tx;
            return top + (bottom - top) * ty;
        }

        private static double Smooth(double t) => t * t * (3 - 2 * t);
    }

    /// <summary>Čtvercová bitmapa v paměti, ze které vznikne dlaždicový štětec.</summary>
    private sealed class Canvas(int size)
    {
        private readonly byte[] _pixels = new byte[size * size * 4];

        public void Fill(Func<int, int, Color> color)
        {
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var c = color(x, y);
                    var i = (y * size + x) * 4;
                    (_pixels[i], _pixels[i + 1], _pixels[i + 2], _pixels[i + 3]) = (c.B, c.G, c.R, c.A);
                }
            }
        }

        public void Ellipse(int cx, int cy, double a, double b, double angle, Color color, double opacity)
        {
            var (sin, cos) = Math.SinCos(angle);
            var reach = (int)Math.Ceiling(a);

            for (var dy = -reach; dy <= reach; dy++)
            {
                for (var dx = -reach; dx <= reach; dx++)
                {
                    var u = dx * cos + dy * sin;
                    var v = -dx * sin + dy * cos;
                    var distance = u * u / (a * a) + v * v / (b * b);
                    if (distance > 1)
                    {
                        continue;
                    }

                    // Přetečení přes okraj se zalomí na druhou stranu dlaždice.
                    var i = (((cy + dy + size) % size) * size + (cx + dx + size) % size) * 4;
                    var mix = opacity * Math.Min(1, (1 - distance) * 2);
                    _pixels[i] = Clamp(_pixels[i] + (color.B - _pixels[i]) * mix);
                    _pixels[i + 1] = Clamp(_pixels[i + 1] + (color.G - _pixels[i + 1]) * mix);
                    _pixels[i + 2] = Clamp(_pixels[i + 2] + (color.R - _pixels[i + 2]) * mix);
                }
            }
        }

        public Brush ToBrush()
        {
            var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, _pixels, size * 4);
            var brush = new ImageBrush(bitmap)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, size, size),
                ViewportUnits = BrushMappingMode.Absolute
            };
            brush.Freeze();
            return brush;
        }
    }
}
