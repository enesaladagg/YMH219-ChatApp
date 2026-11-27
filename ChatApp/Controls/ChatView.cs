using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Rendering;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Controls;

/// <summary>
/// WhatsApp tarzı mesaj görünümü: balonlar, alıntı, tepki, tik, fotoğraf/ses/video/dosya kartları ve sticker.
/// Yalnızca çizer ve tıklamaları bildirir; ağ ve dosya işleri formdadır.
/// </summary>
public class ChatView : Control
{
    /// <summary>Bir mesajın hesaplanmış yerleşimi (y koordinatları öğenin üstüne göredir).</summary>
    private sealed class Box
    {
        public ChatMessage Message = null!;
        public int Version, Top, Height, TextHeight;
        public bool NewDay, ShowSender, Jumbo, Bare; // Bare: balonsuz (sticker, büyük emoji)
        public Rectangle Bubble, Body, Quote;
    }

    private readonly List<Box> _boxes = [];
    private readonly Dictionary<string, Bitmap?> _thumbnails = [];
    private readonly Dictionary<string, float[]> _peaks = [];
    private readonly Font _nameFont = new("Segoe UI Semibold", 9F);
    private readonly Font _smallFont = new("Segoe UI", 8F);
    private readonly Font _jumboFont = new("Segoe UI Emoji", 32F);
    private readonly Font _italicFont = new("Segoe UI", 10F, FontStyle.Italic);
    private readonly Font _iconFont = new("Segoe UI Emoji", 18F);
    private readonly Font _reactionFont = new("Segoe UI Emoji", 10F);
    private readonly Font _avatarFont = new("Segoe UI Semibold", 10F);

    private ChatStore? _store;
    private Conversation? _conversation;
    private string _filter = string.Empty;
    private int _contentHeight, _scroll, _layoutWidth = -1, _dragOffset = -1, _unseen;
    private bool _follow = true;
    private Rectangle _jumpButton;
    private Bitmap? _background;
    private (Size, int, bool, int) _backgroundKey;

    public ChatView()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Font = new Font("Segoe UI", 10.5F);
        Wallpaper.Changed += Invalidate;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VoicePlayer? Player { get; set; }

    public event Action<ChatMessage, Point>? MenuRequested;
    public event Action<ChatMessage>? MediaClicked;

    private int S(int value) => LogicalToDeviceUnits(value);
    private int MaxScroll => Math.Max(0, _contentHeight + S(14) - Height);
    private bool AtBottom => _scroll >= MaxScroll - S(24);

    public void Show(ChatStore store, Conversation conversation)
    {
        _store = store;
        _conversation = conversation;
        _filter = string.Empty;
        _follow = true;
        _unseen = 0;
        _boxes.Clear();
        Rebuild();
        ScrollTo(MaxScroll);
    }

    /// <summary>Konuşma değiştiğinde (yeni mesaj, tik, tepki, indirme) çağrılır.</summary>
    public void Reload()
    {
        int before = _boxes.Count;
        bool follow = _follow;
        Rebuild();
        if (follow)
            ScrollTo(MaxScroll);
        else
            _unseen += Math.Max(0, _boxes.Count - before);
        Invalidate();
    }

    public void Filter(string text)
    {
        _filter = text.Trim();
        Rebuild();
        ScrollTo(MaxScroll);
    }

    public void ScrollToEnd() => ScrollTo(MaxScroll);

    // ---- Yerleşim ----

    private void Rebuild()
    {
        // Değişmeyen mesajların ölçümü yeniden yapılmaz.
        var cache = _layoutWidth == Width
            ? _boxes.ToDictionary(b => b.Message, b => b)
            : new Dictionary<ChatMessage, Box>();
        _layoutWidth = Width;
        _boxes.Clear();
        _contentHeight = S(8);
        if (_conversation is null || Width <= 0)
            return;

        ChatMessage? previous = null;
        IEnumerable<ChatMessage> messages = _conversation.Messages;
        if (_filter.Length > 0)
            messages = messages.Where(m => m.Preview.Contains(_filter, StringComparison.CurrentCultureIgnoreCase));

        foreach (ChatMessage message in messages.TakeLast(500))
        {
            bool newDay = previous is null || previous.Time.Date != message.Time.Date;
            bool showSender = !message.IsOwn && !message.IsSystem && _conversation.Type != ConversationType.Direct &&
                              (newDay || previous!.IsSystem || previous.Sender != message.Sender);
            if (!cache.TryGetValue(message, out Box? box) || box.Version != message.Version ||
                box.NewDay != newDay || box.ShowSender != showSender)
            {
                box = new Box { Message = message, Version = message.Version, NewDay = newDay, ShowSender = showSender };
                Measure(box);
            }

            box.Top = _contentHeight;
            _contentHeight += box.Height;
            _boxes.Add(box);
            previous = message;
        }
    }

    private bool GroupLike => _conversation?.Type != ConversationType.Direct;

    private void Measure(Box box)
    {
        ChatMessage m = box.Message;
        int dpi = DeviceDpi;
        int y = box.NewDay ? S(36) : 0;

        if (m.IsSystem)
        {
            Size size = EmojiText.Measure(PillText(m), _smallFont, dpi, Math.Max(S(120), Width - S(100)));
            box.Bubble = new Rectangle((Width - size.Width - S(24)) / 2, y + S(8), size.Width + S(24), size.Height + S(8));
            box.TextHeight = size.Height;
            box.Height = y + box.Bubble.Height + S(10);
            return;
        }

        y += box.ShowSender ? S(10) : S(4);
        int max = Math.Max(S(220), Math.Min(S(560), (int)(Width * 0.68)));
        box.Jumbo = !m.Deleted && m.Kind == MessageKind.Text && m.ReplyTo is null && EmojiText.IsJumbo(m.Text);
        box.Bare = box.Jumbo || (!m.Deleted && m.Kind == MessageKind.Sticker && m.File is null);

        Size body;
        if (m.Deleted)
            body = EmojiText.Measure(m.Preview, _italicFont, dpi, max);
        else if (box.Jumbo)
            body = EmojiText.Measure(m.Text.Trim(), _jumboFont, dpi, max);
        else
            body = m.Kind switch
            {
                MessageKind.Sticker => new Size(S(150), S(150)),
                MessageKind.Image => ThumbnailSize(m, max),
                MessageKind.Voice => new Size(Math.Min(max, S(270)), S(48)),
                MessageKind.Video => new Size(Math.Min(max, S(280)), S(170)),
                MessageKind.File => new Size(Math.Min(max, S(300)), S(58)),
                _ => EmojiText.Measure(m.Text, Font, dpi, max)
            };

        box.TextHeight = body.Height;
        int inner = body.Width;
        if (box.ShowSender)
            inner = Math.Max(inner, TextRenderer.MeasureText(m.Sender, _nameFont).Width);

        ChatMessage? quoted = m.Deleted ? null : _store?.Message(m.ReplyTo);
        if (quoted is not null)
            inner = Math.Max(inner, Math.Min(max, S(220)));

        int footer = TextRenderer.MeasureText(Footer(m), _smallFont).Width + S(8);
        inner = Math.Max(inner, footer);

        int top = y;
        y += S(7);
        if (box.ShowSender)
            y += S(19);
        if (quoted is not null)
        {
            box.Quote = new Rectangle(0, y, inner, S(42));
            y += S(46);
        }

        int width = inner + S(20);
        int x = m.IsOwn ? Width - width - S(22) : GroupLike ? S(58) : S(20);
        box.Body = new Rectangle(x + S(10), y, body.Width, body.Height);
        box.Quote = quoted is null ? Rectangle.Empty : box.Quote with { X = x + S(10) };
        y += body.Height + S(2);
        y += S(18) + S(3); // saat + tik satırı
        box.Bubble = new Rectangle(x, top, width, y - top);
        if (m.Reactions.Count > 0)
            y += S(18);
        box.Height = y + S(1);
    }

    private Size ThumbnailSize(ChatMessage m, int max)
    {
        Bitmap? image = Thumbnail(m);
        if (image is null)
            return new Size(Math.Min(max, S(260)), S(150));

        double scale = Math.Min(1.5, Math.Min((double)Math.Min(max, S(300)) / image.Width, (double)S(240) / image.Height));
        return new Size(Math.Max(S(90), (int)(image.Width * scale)), Math.Max(S(60), (int)(image.Height * scale)));
    }

    private Bitmap? Thumbnail(ChatMessage m)
    {
        if (m.LocalPath is not { } path)
            return null;
        if (_thumbnails.TryGetValue(path, out Bitmap? cached))
            return cached;

        _thumbnails[path] = null;
        if (m.Kind == MessageKind.Video)
        {
            _ = LoadVideoThumbnailAsync(m, path);
            return null;
        }

        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var source = Image.FromStream(stream);
            double scale = Math.Min(1, 640.0 / Math.Max(source.Width, source.Height));
            _thumbnails[path] = new Bitmap(source,
                Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)));
        }
        catch (Exception)
        {
            // Bozuk veya desteklenmeyen görsel: yer tutucu gösterilir.
        }

        return _thumbnails[path];
    }

    private async Task LoadVideoThumbnailAsync(ChatMessage message, string path)
    {
        Bitmap? image = await CameraRecorder.ThumbnailAsync(path); // devamı UI iş parçacığında
        if (image is null || IsDisposed)
            return;
        _thumbnails[path] = image;
        Invalidate();
    }

    private static string Footer(ChatMessage m)
    {
        string ticks = !m.IsOwn || m.Deleted ? string.Empty : m.Status == DeliveryStatus.Sent ? "  ✓" : "  ✓✓";
        return $"{(m.Edited && !m.Deleted ? "düzenlendi · " : "")}{m.Time:HH:mm}{ticks}";
    }

    private static string PillText(ChatMessage m) =>
        $"{(m.IsError ? "[Hata]" : "[Sistem]")} {m.Text}  ·  {m.Time:HH:mm}";

    // ---- Çizim ----

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        DrawBackground(g);

        if (_layoutWidth != Width)
            Rebuild();

        if (_boxes.Count == 0)
        {
            string text = _filter.Length > 0 ? "Eşleşen mesaj yok." : "Henüz mesaj yok. İlk mesajı sen yaz 👋";
            int width = Math.Min(Width - S(24), EmojiText.Measure(text, Font, DeviceDpi, Width).Width + S(36));
            var pill = new Rectangle((Width - width) / 2, Height / 2 - S(20), width, S(40));
            Theme.FillRounded(g, pill, S(20), Theme.Surface);
            EmojiText.Draw(g, text, Font, DeviceDpi, pill, Theme.Muted, center: true);
            return;
        }

        _scroll = Math.Clamp(_scroll, 0, MaxScroll);
        foreach (Box box in _boxes)
        {
            int top = box.Top - _scroll;
            if (top + box.Height < 0)
                continue;
            if (top > Height)
                break;
            Draw(g, box, top);
        }

        DrawScrollThumb(g);
        DrawJumpButton(g);
    }

    // Arka plan boyut, tema veya seçim değişmedikçe bir kez çizilir (kaydırırken akıcı kalır).
    private void DrawBackground(Graphics g)
    {
        var key = (ClientSize, Wallpaper.Version, Theme.IsDark, Theme.AccentIndex);
        if (_background is null || _backgroundKey != key)
        {
            _background?.Dispose();
            _background = new Bitmap(Math.Max(1, Width), Math.Max(1, Height),
                System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using Graphics canvas = Graphics.FromImage(_background);
            Wallpaper.Paint(canvas, ClientRectangle, DeviceDpi / 96f);
            _backgroundKey = key;
        }

        g.DrawImageUnscaled(_background, 0, 0);
    }

    private void Draw(Graphics g, Box box, int top)
    {
        ChatMessage m = box.Message;
        int dpi = DeviceDpi;

        if (box.NewDay)
        {
            string day = m.Time.Date == DateTime.Today ? "Bugün" : m.Time.ToString("d MMMM yyyy");
            int width = TextRenderer.MeasureText(day, _smallFont).Width + S(20);
            var pill = new Rectangle((Width - width) / 2, top + S(8), width, S(22));
            Theme.FillRounded(g, pill, S(11), Theme.Surface);
            EmojiText.Draw(g, day, _smallFont, dpi, pill, Theme.Muted, center: true);
        }

        Rectangle bubble = box.Bubble with { Y = box.Bubble.Y + top };
        if (m.IsSystem)
        {
            Theme.FillRounded(g, bubble, S(11), m.IsError ? Color.FromArgb(120, 40, 55) : Theme.Surface);
            EmojiText.Draw(g, PillText(m), _smallFont, dpi,
                new Rectangle(bubble.X + S(12), bubble.Y + S(4), bubble.Width - S(22), box.TextHeight + S(2)),
                m.IsError ? Color.White : Theme.Muted);
            return;
        }

        if (!box.Bare)
            Theme.FillRounded(g, bubble, S(12), m.IsOwn ? Theme.OwnBubble : Theme.OtherBubble);

        if (box.ShowSender)
        {
            Theme.DrawAvatar(g, new Rectangle(S(16), bubble.Y, S(32), S(32)), m.Sender, _avatarFont);
            if (!box.Bare)
                TextRenderer.DrawText(g, m.Sender, _nameFont, new Point(bubble.X + S(8), bubble.Y + S(6)),
                    Theme.AvatarColor(m.Sender), TextFormatFlags.NoPrefix);
        }

        if (!box.Quote.IsEmpty && _store?.Message(m.ReplyTo) is { } quoted)
        {
            Rectangle quote = box.Quote with { Y = box.Quote.Y + top };
            Theme.FillRounded(g, quote, S(6), Color.FromArgb(Theme.IsDark ? 40 : 14, 0, 0, 0));
            Theme.FillRounded(g, quote with { Width = S(4) }, S(2), Theme.AvatarColor(quoted.Sender));
            EmojiText.Draw(g, quoted.Sender, _nameFont, dpi,
                new Rectangle(quote.X + S(10), quote.Y + S(2), quote.Width - S(14), S(19)),
                Theme.AvatarColor(quoted.Sender), singleLine: true);
            EmojiText.Draw(g, quoted.Preview.ReplaceLineEndings(" "), _smallFont, dpi,
                new Rectangle(quote.X + S(10), quote.Y + S(21), quote.Width - S(14), S(18)),
                Theme.Muted, singleLine: true);
        }

        Rectangle body = box.Body with { Y = box.Body.Y + top };
        DrawBody(g, box, body);

        var footer = new Rectangle(bubble.X, bubble.Bottom - S(20), bubble.Width - S(8), S(18));
        if (box.Bare)
        {
            int width = TextRenderer.MeasureText(Footer(m), _smallFont).Width + S(6);
            Theme.FillRounded(g, new Rectangle(footer.Right - width, footer.Y, width + S(4), footer.Height), S(8), Theme.Surface);
        }

        TextRenderer.DrawText(g, Footer(m), _smallFont, footer,
            m.IsOwn && m.Status == DeliveryStatus.Read && !m.Deleted ? Theme.ReadTick : Theme.Muted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        if (m.Reactions.Count > 0)
        {
            string text = string.Join("", m.Reactions.Values.Distinct()) +
                          (m.Reactions.Count > 1 ? $" {m.Reactions.Count}" : "");
            int width = EmojiText.Measure(text, _reactionFont, dpi, S(300)).Width + S(14);
            var pill = new Rectangle(m.IsOwn ? bubble.Right - width - S(8) : bubble.X + S(8),
                bubble.Bottom - S(4), width, S(22));
            Theme.FillRounded(g, pill, S(11), Theme.Raised);
            using var border = new Pen(Theme.Window, 2);
            using var path = Theme.RoundedRect(pill, S(11));
            g.DrawPath(border, path);
            EmojiText.Draw(g, text, _reactionFont, dpi, pill, Theme.Text, center: true);
        }
    }

    private void DrawBody(Graphics g, Box box, Rectangle body)
    {
        ChatMessage m = box.Message;
        int dpi = DeviceDpi;
        var roomy = body with { Width = body.Width + S(2), Height = body.Height + S(2) };

        if (m.Deleted)
        {
            EmojiText.Draw(g, m.Preview, _italicFont, dpi, roomy, Theme.Muted);
            return;
        }

        if (box.Jumbo)
        {
            EmojiText.Draw(g, m.Text.Trim(), _jumboFont, dpi, roomy, Theme.Text);
            return;
        }

        switch (m.Kind)
        {
            case MessageKind.Sticker when m.File is null:
                if (StickerPack.Find(m.Text) is { } sticker)
                    StickerPack.Draw(g, body, sticker, dpi);
                else
                    EmojiText.Draw(g, "🏷️ Bilinmeyen sticker", Font, dpi, body, Theme.Muted, center: true);
                break;

            case MessageKind.Sticker:
            case MessageKind.Image:
                DrawPicture(g, m, body, play: false);
                break;

            case MessageKind.Video:
                DrawPicture(g, m, body, play: true);
                break;

            case MessageKind.Voice:
                DrawVoice(g, m, body);
                break;

            case MessageKind.File:
                Theme.FillRounded(g, body, S(8), Color.FromArgb(Theme.IsDark ? 40 : 14, 0, 0, 0));
                EmojiText.Draw(g, "📄", _iconFont, dpi, body with { Width = S(48) }, Theme.Text, center: true);
                var name = new Rectangle(body.X + S(50), body.Y + S(8), body.Width - S(56), S(21));
                EmojiText.Draw(g, m.File?.Name ?? "dosya", _nameFont, dpi, name, Theme.Text, singleLine: true);
                string state = m.Progress is { } p ? $"İndiriliyor %{p}"
                    : m.LocalPath is null ? "indirmek için tıkla" : "açmak için tıkla";
                EmojiText.Draw(g, $"{AttachmentCache.FormatSize(m.File?.Size ?? 0)} · {state}", _smallFont, dpi,
                    name with { Y = name.Bottom + S(2) }, Theme.Muted, singleLine: true);
                break;

            default:
                EmojiText.Draw(g, m.Text, Font, dpi, roomy, Theme.Text);
                break;
        }
    }

    private void DrawPicture(Graphics g, ChatMessage m, Rectangle body, bool play)
    {
        Bitmap? image = Thumbnail(m);
        using (GraphicsPath clip = Theme.RoundedRect(body, S(8)))
        {
            GraphicsState state = g.Save();
            g.SetClip(clip);
            if (image is null)
            {
                using var brush = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
                g.FillRectangle(brush, body);
            }
            else
            {
                // Kırparak doldur.
                double scale = Math.Max((double)body.Width / image.Width, (double)body.Height / image.Height);
                int w = (int)Math.Ceiling(image.Width * scale), h = (int)Math.Ceiling(image.Height * scale);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, body.X + (body.Width - w) / 2, body.Y + (body.Height - h) / 2, w, h);
            }

            g.Restore(state);
        }

        if (play)
        {
            var circle = new Rectangle(body.X + body.Width / 2 - S(26), body.Y + body.Height / 2 - S(26), S(52), S(52));
            using var shade = new SolidBrush(Color.FromArgb(150, 0, 0, 0));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(shade, circle);
            DrawTriangle(g, circle, Color.White);
        }

        string? label = m.Progress is { } p ? $"İndiriliyor %{p}"
            : m.LocalPath is null ? "⬇ indirmek için tıkla"
            : play && m.File is { Seconds: > 0 } f ? ChatMessage.Duration(f.Seconds) : null;
        if (label is not null)
            EmojiText.Draw(g, label, _smallFont, DeviceDpi,
                new Rectangle(body.X, body.Bottom - S(24), body.Width, S(20)), Color.White, center: true);
    }

    private static void DrawTriangle(Graphics g, Rectangle circle, Color color)
    {
        int w = circle.Width;
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush,
        [
            new Point(circle.X + w * 38 / 100, circle.Y + w * 28 / 100),
            new Point(circle.X + w * 74 / 100, circle.Y + w / 2),
            new Point(circle.X + w * 38 / 100, circle.Y + w * 72 / 100)
        ]);
    }

    private void DrawVoice(Graphics g, ChatMessage m, Rectangle body)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var button = new Rectangle(body.X, body.Y + S(6), S(36), S(36));
        using (var accent = new SolidBrush(Theme.Accent))
            g.FillEllipse(accent, button);

        bool playing = Player?.PlayingId == m.Id && Player.IsPlaying;
        if (playing)
        {
            g.FillRectangle(Brushes.White, button.X + S(12), button.Y + S(11), S(4), S(14));
            g.FillRectangle(Brushes.White, button.X + S(20), button.Y + S(11), S(4), S(14));
        }
        else
        {
            DrawTriangle(g, button, Color.White);
        }

        const int bars = 36;
        float[]? peaks = null;
        if (m.LocalPath is { } path && !_peaks.TryGetValue(path, out peaks))
            peaks = _peaks[path] = VoicePlayer.Peaks(path, bars);

        int left = button.Right + S(10), width = body.Right - left;
        double progress = Player?.PlayingId == m.Id ? Player.Progress : 0;
        using var done = new SolidBrush(Theme.ReadTick);
        using var rest = new SolidBrush(Theme.Muted);
        for (int i = 0; i < bars; i++)
        {
            int height = S(3) + (int)((peaks?[i] ?? 0.15f) * S(22));
            g.FillRectangle((double)i / bars < progress ? done : rest,
                left + i * width / bars, body.Y + S(18) - height / 2, Math.Max(2, width / bars - S(2)), height);
        }

        string text = m.Progress is { } p ? $"İndiriliyor %{p}" : "🎤 " + ChatMessage.Duration(m.File?.Seconds ?? 0);
        EmojiText.Draw(g, text, _smallFont, DeviceDpi,
            new Rectangle(left, body.Y + S(32), width, S(16)), Theme.Muted, singleLine: true);
    }

    // ---- Kaydırma ve fare ----

    private Rectangle ThumbBounds()
    {
        if (MaxScroll == 0)
            return Rectangle.Empty;
        int height = Math.Max(S(36), (int)((long)Height * Height / (_contentHeight + S(14))));
        return new Rectangle(Width - S(9), (int)((long)(Height - height) * _scroll / MaxScroll), S(6), height);
    }

    private void DrawScrollThumb(Graphics g)
    {
        Rectangle thumb = ThumbBounds();
        if (!thumb.IsEmpty)
            Theme.FillRounded(g, thumb, S(3), _dragOffset >= 0 ? Theme.Muted : Theme.Border);
    }

    private void DrawJumpButton(Graphics g)
    {
        _jumpButton = Rectangle.Empty;
        if (AtBottom)
        {
            _unseen = 0;
            return;
        }

        string text = _unseen > 0 ? $"↓  {_unseen} yeni mesaj" : "↓  En alta in";
        int width = TextRenderer.MeasureText(text, _nameFont).Width + S(28);
        _jumpButton = new Rectangle((Width - width) / 2, Height - S(40), width, S(30));
        Theme.FillRounded(g, _jumpButton, S(15), _unseen > 0 ? Theme.Accent : Theme.Hover);
        EmojiText.Draw(g, text, _nameFont, DeviceDpi, _jumpButton,
            _unseen > 0 ? Color.White : Theme.Text, center: true);
    }

    private void ScrollTo(int value)
    {
        _scroll = Math.Clamp(value, 0, MaxScroll);
        _follow = AtBottom;
        Invalidate();
    }

    private Box? HitTest(Point point)
    {
        int y = point.Y + _scroll;
        return _boxes.Find(b => y >= b.Top && y < b.Top + b.Height);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollTo(_scroll - e.Delta * S(60) / 120);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        Box? box = HitTest(e.Location);
        var inBox = new Point(e.X, e.Y + _scroll - (box?.Top ?? 0));

        if (e.Button == MouseButtons.Right)
        {
            if (box is { Message.IsSystem: false } && box.Bubble.Contains(inBox))
                MenuRequested?.Invoke(box.Message, PointToScreen(e.Location));
            return;
        }

        if (_jumpButton.Contains(e.Location))
        {
            ScrollTo(MaxScroll);
            return;
        }

        Rectangle thumb = ThumbBounds();
        if (!thumb.IsEmpty && e.X >= thumb.X - S(4))
        {
            _dragOffset = thumb.Contains(thumb.X, e.Y) ? e.Y - thumb.Y : thumb.Height / 2;
            DragTo(e.Y);
            return;
        }

        if (box is null)
            return;

        if (!box.Quote.IsEmpty && box.Quote.Contains(inBox))
        {
            if (_boxes.Find(b => b.Message.Id == box.Message.ReplyTo) is { } original)
                ScrollTo(original.Top - S(20));
        }
        else if (box.Body.Contains(inBox) && box.Message is { Deleted: false, File: not null })
        {
            MediaClicked?.Invoke(box.Message);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragOffset >= 0)
        {
            DragTo(e.Y);
            return;
        }

        Box? box = HitTest(e.Location);
        var inBox = new Point(e.X, e.Y + _scroll - (box?.Top ?? 0));
        bool link = _jumpButton.Contains(e.Location) || (box is not null &&
            (box.Quote.Contains(inBox) || (box.Message is { Deleted: false, File: not null } && box.Body.Contains(inBox))));
        Cursor = link ? Cursors.Hand : Cursors.Default;
    }

    private void DragTo(int mouseY)
    {
        int track = Height - ThumbBounds().Height;
        if (track > 0)
            ScrollTo((int)((long)(mouseY - _dragOffset) * MaxScroll / track));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragOffset = -1;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End ||
        base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        ScrollTo(e.KeyCode switch
        {
            Keys.Up => _scroll - S(40),
            Keys.Down => _scroll + S(40),
            Keys.PageUp => _scroll - Height,
            Keys.PageDown => _scroll + Height,
            Keys.Home => 0,
            Keys.End => MaxScroll,
            _ => _scroll
        });
    }

    protected override void OnResize(EventArgs e)
    {
        // Height burada çoktan değişmiştir; bu yüzden önceki konum _follow alanından okunur.
        bool follow = _follow;
        base.OnResize(e);
        if (Width <= 0)
            return;
        if (_layoutWidth != Width)
            Rebuild();
        ScrollTo(follow ? MaxScroll : _scroll);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        _layoutWidth = -1;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (Font font in new[] { _nameFont, _smallFont, _jumboFont, _italicFont, _iconFont, _reactionFont, _avatarFont })
                font.Dispose();
            Wallpaper.Changed -= Invalidate;
            _background?.Dispose();
            foreach (Bitmap? image in _thumbnails.Values)
                image?.Dispose();
        }

        base.Dispose(disposing);
    }
}
