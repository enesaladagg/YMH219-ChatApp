using YMH219.ChatApp.Rendering;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Controls;

/// <summary>Renkli emoji ve sticker seçici (açılır pencere içinde barınır).</summary>
public class PickerPanel : Control
{
    private readonly Font _emojiFont = new("Segoe UI Emoji", 17F);
    private readonly Font _tabFont = new("Segoe UI Emoji", 13F);
    private readonly Font _hintFont = new("Segoe UI", 8F);
    private int _tab;      // 0..n-1 emoji kategorileri, n: sticker
    private int _scroll;
    private int _hover = -1;

    public PickerPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public event Action<string>? EmojiPicked;
    public event Action<string>? StickerPicked;

    /// <summary>"Kendi görselinden sticker" kutusuna basıldı.</summary>
    public event Action? CustomStickerRequested;

    private static int StickerTab => EmojiCatalog.Categories.Count;
    private bool Stickers => _tab == StickerTab;
    private int Columns => Stickers ? 4 : 8;
    private int Count => Stickers ? StickerPack.All.Count + 1 : EmojiCatalog.Categories[_tab].Items.Count;
    private int Header => LogicalToDeviceUnits(40);
    private int Footer => LogicalToDeviceUnits(22);
    private int Cell => Width / Columns;

    private Rectangle CellBounds(int index) =>
        new(index % Columns * Cell, Header + index / Columns * Cell - _scroll, Cell, Cell);

    private int MaxScroll => Math.Max(0, (Count + Columns - 1) / Columns * Cell - (Height - Header - Footer));

    private int HitTest(Point p)
    {
        if (p.Y < Header || p.Y >= Height - Footer)
            return -1;
        for (int i = 0; i < Count; i++)
            if (CellBounds(i).Contains(p))
                return i;
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Theme.Surface);
        int dpi = DeviceDpi;

        g.SetClip(new Rectangle(0, Header, Width, Height - Header - Footer));
        for (int i = 0; i < Count; i++)
        {
            Rectangle cell = CellBounds(i);
            if (cell.Bottom < Header || cell.Top > Height - Footer)
                continue;
            if (i == _hover)
                Theme.FillRounded(g, cell, LogicalToDeviceUnits(8), Theme.Hover);

            if (!Stickers)
                EmojiText.Draw(g, EmojiCatalog.Categories[_tab].Items[i], _emojiFont, dpi, cell, Theme.Text, center: true);
            else if (i < StickerPack.All.Count)
                StickerPack.Draw(g, Rectangle.Inflate(cell, -4, -4), StickerPack.All[i], dpi);
            else
                EmojiText.Draw(g, "➕\nGörselden", _hintFont, dpi, cell, Theme.Muted, center: true);
        }

        g.ResetClip();

        int tabWidth = Width / (StickerTab + 1);
        using var back = new SolidBrush(Theme.Surface);
        g.FillRectangle(back, 0, 0, Width, Header);
        for (int t = 0; t <= StickerTab; t++)
        {
            var bounds = new Rectangle(t * tabWidth, 0, tabWidth, Header - 3);
            EmojiText.Draw(g, t == StickerTab ? "🏷️" : EmojiCatalog.Categories[t].Icon, _tabFont, dpi, bounds,
                Theme.Text, center: true);
            if (t == _tab)
                Theme.FillRounded(g, new Rectangle(bounds.X + 6, Header - 4, bounds.Width - 12, 4), 2, Theme.Accent);
        }

        g.FillRectangle(back, 0, Height - Footer, Width, Footer);
        TextRenderer.DrawText(g, "Klavyendeki tüm emojiler için: Windows + .", _hintFont,
            new Rectangle(0, Height - Footer, Width, Footer), Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitTest(e.Location);
        if (hit == _hover)
            return;
        _hover = hit;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Y < Header)
        {
            _tab = Math.Min(StickerTab, e.X / Math.Max(1, Width / (StickerTab + 1)));
            _scroll = 0;
            _hover = -1;
            Invalidate();
            return;
        }

        int hit = HitTest(e.Location);
        if (hit < 0)
            return;
        if (!Stickers)
            EmojiPicked?.Invoke(EmojiCatalog.Categories[_tab].Items[hit]);
        else if (hit < StickerPack.All.Count)
            StickerPicked?.Invoke(StickerPack.All[hit].Id);
        else
            CustomStickerRequested?.Invoke();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _scroll = Math.Clamp(_scroll - e.Delta / 3, 0, MaxScroll);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _emojiFont.Dispose();
            _tabFont.Dispose();
            _hintFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
