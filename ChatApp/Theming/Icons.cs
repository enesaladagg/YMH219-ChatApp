using System.Drawing.Text;

namespace YMH219.ChatApp.Theming;

/// <summary>
/// Windows'un yerleşik ikon yazı tipinden (Segoe Fluent Icons / MDL2) ikonlar: her ölçekte keskin ve tek tip.
/// </summary>
public static class Icons
{
    public const string Emoji = "", Attach = "", Video = "", Microphone = "",
        Send = "", Search = "", Export = "", Group = "", Palette = "",
        AddMember = "", Leave = "", Close = "", Delete = "", Power = "",
        Connect = "", Play = "", Stop = "", Announce = "", Block = "",
        Server = "", Person = "", Flash = "", Picture = "", Document = "",
        Music = "", Reply = "", Forward = "", Copy = "", Edit = "",
        Save = "", Heart = "", Back = "", Check = "", Chat = "";

    private static readonly string Family = new InstalledFontCollection().Families
        .Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

    private static readonly Dictionary<float, Font> Fonts = [];

    public static Font Font(float points)
    {
        if (!Fonts.TryGetValue(points, out Font? font))
            Fonts[points] = font = new Font(Family, points);
        return font;
    }

    /// <summary>Menü öğeleri için ikonun resmi.</summary>
    public static Bitmap Image(string glyph, Color color, int size)
    {
        var bitmap = new Bitmap(size, size);
        using Graphics g = Graphics.FromImage(bitmap);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var font = new Font(Family, size * 0.78f, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(glyph, font, brush, new RectangleF(0, 0, size, size), format);
        return bitmap;
    }
}
