using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace YMH219.ChatApp.Theming;

public enum WallpaperStyle
{
    Plain,
    Dots,
    Aurora,
    Sunset,
    Ocean,
    Code,
    Bubbles,
    Image
}

/// <summary>
/// Sohbet arka planı. Hazır olanlar kodla çizilir ve seçili temaya / vurgu rengine uyar;
/// kullanıcı kendi resmini de seçebilir. Tüm pencereler aynı ayarı paylaşır.
/// </summary>
public static class Wallpaper
{
    public static readonly IReadOnlyList<(WallpaperStyle Style, string Name)> Presets =
    [
        (WallpaperStyle.Plain, "Sade"), (WallpaperStyle.Dots, "Noktalar"), (WallpaperStyle.Aurora, "Aurora"),
        (WallpaperStyle.Sunset, "Gün batımı"), (WallpaperStyle.Ocean, "Okyanus"), (WallpaperStyle.Code, "Kod"),
        (WallpaperStyle.Bubbles, "Baloncuk")
    ];

    private static Bitmap? _image;

    public static WallpaperStyle Style { get; private set; } = WallpaperStyle.Dots;
    public static string? ImagePath { get; private set; }

    /// <summary>Resim üzerine okunabilirlik için bindirilen karartma / aydınlatma yüzdesi (0-80).</summary>
    public static int Dim { get; private set; } = 35;

    public static bool HasImage => _image is not null;

    /// <summary>Her değişiklikte artar; çizim önbelleği buna bakar.</summary>
    public static int Version { get; private set; }

    public static event Action? Changed;

    public static void Select(WallpaperStyle style)
    {
        if (style == WallpaperStyle.Image && _image is null)
            return;
        Style = style;
        Notify();
    }

    public static void SetDim(int percent)
    {
        Dim = Math.Clamp(percent, 0, 80);
        Notify();
    }

    /// <summary>Resmi yükler (en uzun kenar 2000 piksele indirilir). Okunamazsa false döner.</summary>
    public static bool TryLoadImage(string path)
    {
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var source = Image.FromStream(stream);
            double scale = Math.Min(1, 2000.0 / Math.Max(source.Width, source.Height));
            var copy = new Bitmap(Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)),
                PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(copy))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, copy.Width, copy.Height);
            }

            _image?.Dispose();
            _image = copy;
            ImagePath = path;
            Notify();
            return true;
        }
        catch (Exception) // GDI+ bozuk dosyada farklı istisna türleri fırlatır.
        {
            return false;
        }
    }

    private static void Notify()
    {
        Version++;
        Changed?.Invoke();
    }

    /// <summary>Verilen alanı seçili (veya belirtilen) arka planla doldurur.</summary>
    /// <param name="unit">96 DPI'daki 1 pikselin karşılığı.</param>
    public static void Paint(Graphics g, Rectangle r, float unit, WallpaperStyle? preview = null)
    {
        if (r.Width <= 0 || r.Height <= 0)
            return;

        WallpaperStyle style = preview ?? Style;
        GraphicsState state = g.Save();
        g.SetClip(r, CombineMode.Intersect);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var back = new SolidBrush(Theme.Window))
            g.FillRectangle(back, r);

        bool dark = Theme.IsDark;
        Color pattern = Theme.Pattern;
        switch (style)
        {
            case WallpaperStyle.Dots:
            {
                int step = (int)(22 * unit);
                float size = 3 * unit;
                using var brush = new SolidBrush(dark ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(40, 20, 30, 80));
                for (int row = 0; row * step < r.Height; row++)
                    for (int x = row % 2 * step / 2; x < r.Width; x += step)
                        g.FillEllipse(brush, r.X + x, r.Y + row * step, size, size);
                break;
            }

            case WallpaperStyle.Aurora:
                Glow(g, r, 0.15f, 0.2f, 0.9f, Theme.Accent, dark ? 110 : 90);
                Glow(g, r, 0.9f, 0.45f, 0.8f, Color.FromArgb(40, 200, 180), dark ? 80 : 70);
                Glow(g, r, 0.35f, 0.95f, 0.9f, Color.FromArgb(180, 80, 220), dark ? 80 : 60);
                break;

            case WallpaperStyle.Sunset:
                Gradient(g, r,
                    dark ? Color.FromArgb(30, 22, 52) : Color.FromArgb(255, 236, 214),
                    dark ? Color.FromArgb(112, 48, 62) : Color.FromArgb(246, 196, 214));
                break;

            case WallpaperStyle.Ocean:
                Gradient(g, r,
                    dark ? Color.FromArgb(8, 24, 46) : Color.FromArgb(218, 241, 252),
                    dark ? Color.FromArgb(10, 74, 82) : Color.FromArgb(184, 228, 220));
                break;

            case WallpaperStyle.Code:
            {
                string[] glyphs = ["</>", "{ }", ";", "=>", "( )", "#", "&&", "[ ]", "//", "++"];
                using var font = new Font("Consolas", 13 * unit, FontStyle.Bold, GraphicsUnit.Pixel);
                using var brush = new SolidBrush(dark ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(36, 20, 30, 80));
                int step = (int)(68 * unit);
                for (int row = 0; row * step < r.Height; row++)
                    for (int column = 0; column * step < r.Width; column++)
                        g.DrawString(glyphs[(row * 3 + column * 7) % glyphs.Length], font, brush,
                            r.X + column * step + row % 2 * step / 2 + 8 * unit, r.Y + row * step + 12 * unit);
                break;
            }

            case WallpaperStyle.Bubbles:
            {
                var random = new Random(219); // Sabit tohum: her çizimde aynı yerleşim.
                int count = Math.Clamp(r.Width * r.Height / (int)(14000 * unit * unit), 8, 90);
                for (int i = 0; i < count; i++)
                {
                    float size = (14 + random.Next(70)) * unit;
                    using var brush = new SolidBrush(Color.FromArgb(dark ? 22 : 30, Theme.Accent));
                    g.FillEllipse(brush, r.X + random.Next(r.Width) - size / 2, r.Y + random.Next(r.Height) - size / 2,
                        size, size);
                }

                break;
            }

            case WallpaperStyle.Image when _image is not null:
            {
                double scale = Math.Max((double)r.Width / _image.Width, (double)r.Height / _image.Height);
                int w = (int)Math.Ceiling(_image.Width * scale), h = (int)Math.Ceiling(_image.Height * scale);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_image, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
                using var shade = new SolidBrush(Color.FromArgb(Dim * 255 / 100, dark ? Color.Black : Color.White));
                g.FillRectangle(shade, r);
                break;
            }

            default:
                using (var plain = new SolidBrush(Color.FromArgb(90, pattern)))
                    g.FillRectangle(plain, r);
                break;
        }

        g.Restore(state);
    }

    private static void Gradient(Graphics g, Rectangle r, Color from, Color to)
    {
        using var brush = new LinearGradientBrush(r, from, to, 65f);
        g.FillRectangle(brush, r);
    }

    private static void Glow(Graphics g, Rectangle r, float x, float y, float radius, Color color, int alpha)
    {
        float size = Math.Max(r.Width, r.Height) * radius;
        var bounds = new RectangleF(r.X + r.Width * x - size / 2, r.Y + r.Height * y - size / 2, size, size);
        using var path = new GraphicsPath();
        path.AddEllipse(bounds);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = Color.FromArgb(alpha, color),
            SurroundColors = [Color.FromArgb(0, color)]
        };
        g.FillPath(brush, path);
    }
}
