using System.Drawing.Drawing2D;
using YMH219.ChatApp.Rendering;

namespace YMH219.ChatApp.Services;

public sealed record Sticker(string Id, string Emoji, string Caption, Color From, Color To);

/// <summary>
/// Uygulamaya özgü "YMH Stickers" paketi. Görseller kodla çizilir (telifsiz, dosyasız);
/// ağda yalnızca sticker kimliği taşınır.
/// </summary>
public static class StickerPack
{
    public static readonly IReadOnlyList<Sticker> All =
    [
        new("selam", "👋", "Selam!", Color.FromArgb(255, 170, 90), Color.FromArgb(235, 90, 120)),
        new("derlendi", "✅", "Derlendi!", Color.FromArgb(60, 200, 140), Color.FromArgb(30, 130, 150)),
        new("bug", "🐛", "Bug var!", Color.FromArgb(240, 100, 100), Color.FromArgb(150, 50, 110)),
        new("kodluyor", "👨‍💻", "Kodluyorum", Color.FromArgb(110, 120, 245), Color.FromArgb(60, 60, 150)),
        new("kahve", "☕", "Kahve molası", Color.FromArgb(180, 130, 95), Color.FromArgb(100, 70, 55)),
        new("deadline", "😭", "Deadline!", Color.FromArgb(90, 160, 240), Color.FromArgb(70, 80, 170)),
        new("harika", "🤩", "Harika!", Color.FromArgb(245, 200, 70), Color.FromArgb(240, 120, 60)),
        new("tesekkur", "🙏", "Teşekkürler", Color.FromArgb(180, 130, 240), Color.FromArgb(100, 80, 180)),
        new("tamam", "👌", "Tamamdır", Color.FromArgb(70, 200, 210), Color.FromArgb(40, 110, 160)),
        new("tebrik", "🎉", "Tebrikler", Color.FromArgb(245, 110, 180), Color.FromArgb(130, 80, 200)),
        new("efsane", "🔥", "Efsane", Color.FromArgb(255, 130, 60), Color.FromArgb(180, 40, 60)),
        new("uyku", "😴", "İyi geceler", Color.FromArgb(90, 100, 170), Color.FromArgb(35, 40, 80))
    ];

    public static Sticker? Find(string id) => All.FirstOrDefault(s => s.Id == id);

    public static void Draw(Graphics g, Rectangle r, Sticker sticker, int dpi)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var blob = Rectangle.Inflate(r, -r.Width / 20, -r.Height / 20);
        using (var path = Theming.Theme.RoundedRect(blob, blob.Width / 3))
        using (var brush = new LinearGradientBrush(blob, sticker.From, sticker.To, 55f))
        using (var outline = new Pen(Color.White, Math.Max(2, r.Width / 40f)))
        {
            g.FillPath(brush, path);
            g.DrawPath(outline, path);
        }

        float scale = r.Width / 150f * 96f / dpi;
        using var emojiFont = new Font("Segoe UI Emoji", 44f * scale);
        using var captionFont = new Font("Segoe UI", 11.5f * scale, FontStyle.Bold);
        EmojiText.Draw(g, sticker.Emoji, emojiFont, dpi,
            new Rectangle(r.X, r.Y + r.Height / 12, r.Width, r.Height * 58 / 100), Color.White, center: true);
        EmojiText.Draw(g, sticker.Caption, captionFont, dpi,
            new Rectangle(r.X, r.Y + r.Height * 66 / 100, r.Width, r.Height / 5), Color.White, center: true);
    }
}
