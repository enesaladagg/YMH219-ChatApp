using System.Numerics;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using DrawingColor = System.Drawing.Color;
using DrawingFont = System.Drawing.Font;
using DrawingSize = System.Drawing.Size;

namespace YMH219.ChatApp.Rendering;

/// <summary>
/// Renkli emoji destekli metin çizimi. GDI/GDI+ emojileri tek renk çizdiği için DirectWrite + Direct2D
/// kullanılır; sonuç yine WinForms'un Graphics yüzeyine (HDC) yazılır. Yalnızca UI iş parçacığından çağrılır.
/// </summary>
public static class EmojiText
{
    private static readonly ID2D1Factory D2D = D2D1.D2D1CreateFactory<ID2D1Factory>();
    private static readonly IDWriteFactory Write = DWrite.DWriteCreateFactory<IDWriteFactory>();
    private static readonly Dictionary<(string Family, float Pixels, bool Bold, bool Italic), IDWriteTextFormat> Formats = [];
    private static ID2D1DCRenderTarget? _target;

    private static ID2D1DCRenderTarget Target => _target ??= D2D.CreateDCRenderTarget(new RenderTargetProperties(
        new Vortice.DCommon.PixelFormat(Vortice.DXGI.Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied))
    {
        DpiX = 96, // 1 birim = 1 piksel; ölçeklemeyi yazı boyutunda kendimiz yapıyoruz.
        DpiY = 96
    });

    private static IDWriteTextFormat Format(DrawingFont font, int dpi)
    {
        var key = (font.FontFamily.Name, font.SizeInPoints * dpi / 72f, font.Bold, font.Italic);
        if (!Formats.TryGetValue(key, out IDWriteTextFormat? format))
        {
            format = Write.CreateTextFormat(key.Name,
                key.Bold ? FontWeight.SemiBold : FontWeight.Normal,
                key.Italic ? Vortice.DirectWrite.FontStyle.Italic : Vortice.DirectWrite.FontStyle.Normal,
                key.Item2);
            Formats[key] = format;
        }

        return format;
    }

    private static IDWriteTextLayout Layout(string text, DrawingFont font, int dpi, float width, float height,
        bool singleLine)
    {
        IDWriteTextLayout layout = Write.CreateTextLayout(text, Format(font, dpi), Math.Max(1, width), Math.Max(1, height));
        if (singleLine)
        {
            layout.WordWrapping = WordWrapping.NoWrap;
            using IDWriteInlineObject ellipsis = Write.CreateEllipsisTrimmingSign(layout);
            layout.SetTrimming(new Trimming { Granularity = TrimmingGranularity.Character }, ellipsis);
        }
        else
        {
            layout.WordWrapping = WordWrapping.Wrap; // Boşluksuz uzun kelimeler de bölünür.
        }

        return layout;
    }

    public static DrawingSize Measure(string text, DrawingFont font, int dpi, int maxWidth)
    {
        using IDWriteTextLayout layout = Layout(text, font, dpi, maxWidth, 100000, singleLine: false);
        var metrics = layout.Metrics;
        return new DrawingSize((int)Math.Ceiling(metrics.WidthIncludingTrailingWhitespace) + 1,
            (int)Math.Ceiling(metrics.Height));
    }

    /// <param name="clip">Çizimin taşamayacağı alan (genellikle kontrolün görünen kısmı).</param>
    public static void Draw(Graphics g, string text, DrawingFont font, int dpi, Rectangle bounds, DrawingColor color,
        bool singleLine = false, bool center = false)
    {
        if (text.Length == 0 || bounds.Width <= 0 || bounds.Height <= 0)
            return;

        // HDC, Graphics'in dönüşümünü taşımaz; öteleme elle eklenir.
        var origin = g.Transform.Elements;
        bounds.Offset((int)origin[4], (int)origin[5]);

        using IDWriteTextLayout layout = Layout(text, font, dpi, bounds.Width, bounds.Height, singleLine);
        if (center)
        {
            layout.TextAlignment = Vortice.DirectWrite.TextAlignment.Center;
            layout.ParagraphAlignment = ParagraphAlignment.Center;
        }
        else if (singleLine)
        {
            layout.ParagraphAlignment = ParagraphAlignment.Center;
        }

        var surface = Rectangle.Round(g.VisibleClipBounds);
        surface.Offset((int)origin[4], (int)origin[5]);
        var area = Rectangle.Intersect(bounds, surface);
        if (area.IsEmpty)
            return;

        IntPtr hdc = g.GetHdc();
        try
        {
            ID2D1DCRenderTarget target = Target;
            target.BindDC(hdc, new Vortice.RawRect(area.Left, area.Top, area.Right, area.Bottom));
            target.BeginDraw();
            target.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
            using ID2D1SolidColorBrush brush = target.CreateSolidColorBrush(
                new Color4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f));
            target.DrawTextLayout(new Vector2(bounds.X - area.X, bounds.Y - area.Y), layout, brush,
                DrawTextOptions.EnableColorFont);
            if (target.EndDraw().Failure)
            {
                _target?.Dispose();
                _target = null; // Aygıt kaybı: sonraki çizimde yeniden oluşturulur.
            }
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }
    }

    /// <summary>Metin yalnızca birkaç emojiden mi oluşuyor? (WhatsApp'taki büyük emoji görünümü.)</summary>
    public static bool IsJumbo(string text)
    {
        var elements = System.Globalization.StringInfo.GetTextElementEnumerator(text.Trim());
        int count = 0;
        while (elements.MoveNext())
        {
            string element = elements.GetTextElement();
            if (string.IsNullOrWhiteSpace(element))
                continue;
            int code = char.ConvertToUtf32(element, 0);
            bool emoji = code is >= 0x1F000 or (>= 0x2600 and <= 0x27BF) or (>= 0x2B00 and <= 0x2BFF);
            if (!emoji || ++count > 3)
                return false;
        }

        return count > 0;
    }
}
