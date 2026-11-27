using System.ComponentModel;
using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

/// <summary>Görünüm ayarları: tema, renk paleti ve sohbet arka planı. Seçimler anında uygulanır.</summary>
internal sealed class AppearanceForm : Form
{
    /// <summary>Seçilebilir kutucuk ızgarası (renk daireleri ve arka plan önizlemeleri).</summary>
    private sealed class Swatches : Control
    {
        private readonly int _columns;
        private readonly Size _cell;
        private int _hover = -1;

        public Swatches(int columns, Size cell)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            _columns = columns;
            _cell = cell;
            Cursor = Cursors.Hand;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<int> Count { get; set; } = () => 0;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Action<Graphics, Rectangle, int> Item { get; set; } = (_, _, _) => { };

        public event Action<int>? Picked;

        private Rectangle Cell(int index)
        {
            int w = LogicalToDeviceUnits(_cell.Width), h = LogicalToDeviceUnits(_cell.Height);
            return new Rectangle(index % _columns * w, index / _columns * h, w, h);
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < Count(); i++)
                if (Cell(i).Contains(p))
                    return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Window);
            for (int i = 0; i < Count(); i++)
            {
                Rectangle cell = Cell(i);
                if (i == _hover)
                    Theme.FillRounded(e.Graphics, Rectangle.Inflate(cell, -1, -1), LogicalToDeviceUnits(10), Theme.Hover);
                Item(e.Graphics, Rectangle.Inflate(cell, -LogicalToDeviceUnits(5), -LogicalToDeviceUnits(5)), i);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            if (hit != _hover)
            {
                _hover = hit;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int hit = HitTest(e.Location);
            if (hit >= 0)
                Picked?.Invoke(hit);
        }
    }

    private readonly ModernButton _dark = new() { Text = "Koyu", Bounds = new Rectangle(20, 40, 120, 36) };
    private readonly ModernButton _light = new() { Text = "Açık", Bounds = new Rectangle(148, 40, 120, 36) };
    private readonly Swatches _colors = new(8, new Size(55, 55)) { Bounds = new Rectangle(20, 118, 440, 55) };
    private readonly Swatches _walls = new(4, new Size(110, 96)) { Bounds = new Rectangle(20, 212, 440, 192) };
    private readonly Label _dimLabel = new() { Bounds = new Rectangle(20, 416, 200, 24), Tag = "muted" };
    private readonly TrackBar _dim = new()
    {
        Bounds = new Rectangle(220, 412, 240, 34), Minimum = 0, Maximum = 80, TickStyle = TickStyle.None, AutoSize = false
    };
    private readonly ModernButton _done = new() { Text = "Tamam", Icon = Icons.Check, Bounds = new Rectangle(340, 458, 120, 38) };
    private readonly Font _tileFont = new("Segoe UI", 8F);

    public AppearanceForm()
    {
        Text = "Görünüm";
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(480, 510);
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;

        Label Heading(string text, int y) => new()
        {
            Text = text, Bounds = new Rectangle(20, y, 440, 22), Tag = "muted", Font = new Font("Segoe UI Semibold", 9F)
        };

        Controls.AddRange([Heading("TEMA", 14), _dark, _light, Heading("RENK PALETİ", 92), _colors,
            Heading("SOHBET ARKA PLANI", 188), _walls, _dimLabel, _dim, _done]);

        _colors.Count = () => Theme.Accents.Count;
        _colors.Item = DrawColor;
        _colors.Picked += i => Theme.Set(Theme.IsDark, i);

        _walls.Count = () => Wallpaper.Presets.Count + 1; // Son kutu: kendi resmin.
        _walls.Item = DrawWallpaper;
        _walls.Picked += PickWallpaper;

        _dark.Click += (_, _) => Theme.Set(true, Theme.AccentIndex);
        _light.Click += (_, _) => Theme.Set(false, Theme.AccentIndex);
        _dim.Value = Wallpaper.Dim;
        _dim.ValueChanged += (_, _) => Wallpaper.SetDim(_dim.Value);
        _done.Click += (_, _) => Close();
        CancelButton = _done;

        Theme.Apply(this);
        Dialogs.ScaleToDpi(this, null);
        Theme.Changed += Sync;
        Wallpaper.Changed += Sync;
        Sync();
    }

    private void Sync()
    {
        _dark.Variant = Theme.IsDark ? ButtonVariant.Primary : ButtonVariant.Secondary;
        _light.Variant = Theme.IsDark ? ButtonVariant.Secondary : ButtonVariant.Primary;
        _dim.Visible = _dimLabel.Visible = Wallpaper.Style == WallpaperStyle.Image;
        _dimLabel.Text = $"Resmi yumuşat: %{Wallpaper.Dim}";
        _dim.BackColor = Theme.Window;
        Invalidate(true);
    }

    private void DrawColor(Graphics g, Rectangle r, int index)
    {
        AccentColor accent = Theme.Accents[index];
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Rectangle dot = Rectangle.Inflate(r, -r.Width / 10, -r.Height / 10);
        using var brush = new SolidBrush(accent.Color);
        g.FillEllipse(brush, dot);
        if (index != Theme.AccentIndex)
            return;
        using var ring = new Pen(Theme.Text, LogicalToDeviceUnits(2));
        g.DrawEllipse(ring, r);
        TextRenderer.DrawText(g, Icons.Check, Icons.Font(11F), dot, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void DrawWallpaper(Graphics g, Rectangle r, int index)
    {
        bool custom = index == Wallpaper.Presets.Count;
        WallpaperStyle style = custom ? WallpaperStyle.Image : Wallpaper.Presets[index].Style;
        string name = custom ? "Resim seç…" : Wallpaper.Presets[index].Name;
        var tile = new Rectangle(r.X, r.Y, r.Width, r.Height - LogicalToDeviceUnits(18));

        using (var path = Theme.RoundedRect(tile, LogicalToDeviceUnits(8)))
        {
            var state = g.Save();
            g.SetClip(path);
            Wallpaper.Paint(g, tile, DeviceDpi / 96f * 0.6f, custom && !Wallpaper.HasImage ? WallpaperStyle.Plain : style);
            g.Restore(state);
            bool selected = Wallpaper.Style == style;
            using var border = new Pen(selected ? Theme.Accent : Theme.Border, selected ? LogicalToDeviceUnits(3) : 1);
            g.DrawPath(border, path);
        }

        if (custom && !Wallpaper.HasImage)
            TextRenderer.DrawText(g, Icons.Picture, Icons.Font(16F), tile, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(g, name, _tileFont, new Rectangle(r.X, tile.Bottom + 2, r.Width, r.Bottom - tile.Bottom),
            Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
    }

    private void PickWallpaper(int index)
    {
        if (index < Wallpaper.Presets.Count)
        {
            Wallpaper.Select(Wallpaper.Presets[index].Style);
            return;
        }

        // Her tıklamada yeni resim seçilebilir; vazgeçilirse önceki resme dönülür.
        using var dialog = new OpenFileDialog { Filter = "Görseller|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            Wallpaper.Select(WallpaperStyle.Image);
            return;
        }

        if (!AppearanceStore.UseImage(dialog.FileName))
            MessageBox.Show(this, "Bu resim açılamadı.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Theme.Changed -= Sync;
        Wallpaper.Changed -= Sync;
        AppearanceStore.Save();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _tileFont.Dispose();
        base.Dispose(disposing);
    }
}
