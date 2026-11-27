using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Controls;

/// <summary>Temaya uyan, ikonlu açılır menü (dışa aktar, ek, mesaj menüsü).</summary>
internal static class ThemedMenu
{
    private sealed class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Theme.Hover;
        public override Color MenuItemSelected => Theme.Hover;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Surface;
    }

    private sealed class Renderer : ToolStripProfessionalRenderer
    {
        public Renderer() : base(new Colors()) => RoundedEdges = false;

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.Muted;
            base.OnRenderArrow(e);
        }
    }

    public static ContextMenuStrip Create(Control owner)
    {
        int size = owner.LogicalToDeviceUnits(18);
        var menu = new ContextMenuStrip
        {
            Renderer = new Renderer(),
            Font = new Font("Segoe UI", 10F),
            ImageScalingSize = new Size(size, size),
            Padding = new Padding(2, 6, 2, 6)
        };
        // Menü kapandıktan sonra (tıklama işlendikten sonra) kaynakları bırak.
        menu.Closed += (_, _) => owner.BeginInvoke(menu.Dispose);
        return menu;
    }

    public static ToolStripMenuItem Add(this ContextMenuStrip menu, string? icon, string text, EventHandler? click = null)
    {
        var item = new ToolStripMenuItem(text, icon is null ? null : Icons.Image(icon, Theme.Muted, menu.ImageScalingSize.Width), click)
        {
            Padding = new Padding(4, 6, 4, 6)
        };
        menu.Items.Add(item);
        return item;
    }
}
