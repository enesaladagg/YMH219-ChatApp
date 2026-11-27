using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Controls;

/// <summary>Kenarlıksız bir TextBox için yuvarlak köşeli, odakta vurgulanan kap.</summary>
public class RoundedPanel : Panel
{
    public RoundedPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is { } child)
        {
            child.Enter += (_, _) => Invalidate();
            child.Leave += (_, _) => Invalidate();
            child.EnabledChanged += (_, _) => Invalidate();
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Controls.Count > 0)
            Controls[0].Focus();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Window);
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        int radius = LogicalToDeviceUnits(8);
        Theme.FillRounded(e.Graphics, bounds, radius, Theme.Raised);

        using var pen = new Pen(ContainsFocus ? Theme.Accent : Theme.Border);
        using var path = Theme.RoundedRect(bounds, radius);
        e.Graphics.DrawPath(pen, path);
    }
}
