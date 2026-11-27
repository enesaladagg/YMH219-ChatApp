using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Controls;

public enum ButtonVariant
{
    Primary,
    Secondary,
    Danger,
    Ghost
}

/// <summary>
/// İkonlu, hap biçimli buton. Yalnız ikon verilirse yuvarlak olur; üzerine gelme, basılma,
/// odak ve devre dışı durumlarını kendisi çizer.
/// </summary>
public class ModernButton : Button
{
    private bool _hover;
    private bool _pressed;
    private ButtonVariant _variant = ButtonVariant.Primary;
    private string _icon = string.Empty;
    private float _iconSize = 12F;

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }

    [DefaultValue(ButtonVariant.Primary)]
    public ButtonVariant Variant
    {
        get => _variant;
        set { _variant = value; Invalidate(); }
    }

    /// <summary>İkon yazı tipindeki karakter (bkz. <see cref="Icons"/>).</summary>
    [DefaultValue("")]
    public string Icon
    {
        get => _icon;
        set { _icon = value; Invalidate(); }
    }

    [DefaultValue(12F)]
    public float IconSize
    {
        get => _iconSize;
        set { _iconSize = value; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { _hover = _pressed = false; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Color parent = Parent?.BackColor ?? Theme.Window;
        bool iconOnly = Text.Length == 0 && Icon.Length > 0;
        bool filled = Variant is ButtonVariant.Primary or ButtonVariant.Danger;

        Color back = Variant switch
        {
            ButtonVariant.Primary => _hover ? Theme.AccentHover : Theme.Accent,
            ButtonVariant.Danger => _hover ? ControlPaint.Light(Theme.Danger, 0.2f) : Theme.Danger,
            ButtonVariant.Ghost => _hover ? Theme.Hover : parent,
            _ => _hover ? Theme.Hover : Theme.Raised
        };
        if (_pressed)
            back = ControlPaint.Dark(back, 0.05f);

        Color fore = filled ? Color.White : Theme.Text;
        Color iconColor = filled ? Color.White : Variant == ButtonVariant.Ghost && !_hover ? Theme.Muted : Theme.Accent;
        if (!Enabled)
        {
            back = Variant == ButtonVariant.Ghost ? parent : Theme.Raised;
            fore = iconColor = Color.FromArgb(Theme.Muted.R, Theme.Muted.G, Theme.Muted.B);
        }

        g.Clear(parent);
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        if (_pressed)
            bounds.Inflate(-1, -1);
        int radius = bounds.Height / 2; // Hap / daire.
        Theme.FillRounded(g, bounds, radius, back);

        if (Variant == ButtonVariant.Secondary && Enabled)
        {
            using var border = new Pen(_hover ? Theme.Accent : Theme.Border);
            using GraphicsPath path = Theme.RoundedRect(bounds, radius);
            g.DrawPath(border, path);
        }

        if (Focused && ShowFocusCues)
        {
            using var pen = new Pen(Theme.Text);
            using GraphicsPath path = Theme.RoundedRect(Rectangle.Inflate(bounds, -3, -3), radius - 3);
            g.DrawPath(pen, path);
        }

        const TextFormatFlags center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                       TextFormatFlags.NoPrefix;
        if (iconOnly)
        {
            TextRenderer.DrawText(g, Icon, Icons.Font(IconSize), bounds, iconColor, center);
            return;
        }

        if (Icon.Length == 0)
        {
            TextRenderer.DrawText(g, Text, Font, bounds, fore, center | TextFormatFlags.EndEllipsis);
            return;
        }

        Font iconFont = Icons.Font(IconSize);
        int iconWidth = TextRenderer.MeasureText(g, Icon, iconFont, Size, TextFormatFlags.NoPadding).Width;
        int textWidth = TextRenderer.MeasureText(g, Text, Font, Size, TextFormatFlags.NoPadding).Width;
        int gap = LogicalToDeviceUnits(8);
        int left = Math.Max(gap, (Width - iconWidth - gap - textWidth) / 2);
        TextRenderer.DrawText(g, Icon, iconFont, new Rectangle(left, bounds.Y, iconWidth, bounds.Height), iconColor,
            center | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, Text, Font,
            new Rectangle(left + iconWidth + gap, bounds.Y, Width - left - iconWidth - gap - 4, bounds.Height), fore,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
            TextFormatFlags.EndEllipsis);
    }
}
