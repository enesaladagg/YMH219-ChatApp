using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace YMH219.ChatApp.Theming;

/// <summary>Seçilebilir vurgu rengi ve ona uyan kendi balonu tonları.</summary>
public sealed record AccentColor(string Name, Color Color, Color DarkBubble, Color LightBubble);

/// <summary>Bir temanın renk takımı.</summary>
public sealed record Palette(
    Color Window, Color Surface, Color Raised, Color Hover, Color Border, Color Text, Color Muted,
    Color OtherBubble, Color Pattern);

/// <summary>
/// Tek merkezden renk ve çizim yardımcıları. WhatsApp'ın düzeni, kendine özgü "ağ mavisi–mor" kimlikle;
/// koyu ve açık tema çalışma anında değiştirilebilir.
/// </summary>
public static class Theme
{
    private static readonly Palette Dark = new(
        Window: Color.FromArgb(15, 17, 24), Surface: Color.FromArgb(23, 26, 36), Raised: Color.FromArgb(33, 37, 50),
        Hover: Color.FromArgb(44, 49, 66), Border: Color.FromArgb(50, 56, 74), Text: Color.FromArgb(233, 235, 243),
        Muted: Color.FromArgb(143, 150, 172), OtherBubble: Color.FromArgb(33, 37, 50),
        Pattern: Color.FromArgb(30, 34, 47));

    private static readonly Palette Light = new(
        Window: Color.FromArgb(238, 239, 247), Surface: Color.FromArgb(255, 255, 255), Raised: Color.FromArgb(243, 244, 250),
        Hover: Color.FromArgb(231, 232, 244), Border: Color.FromArgb(213, 216, 230), Text: Color.FromArgb(28, 31, 44),
        Muted: Color.FromArgb(104, 110, 132),
        OtherBubble: Color.FromArgb(255, 255, 255), Pattern: Color.FromArgb(224, 226, 240));

    private static Palette _current = Light; // Varsayılan tema açık; kullanıcının seçimi kaydedilir.

    public static bool IsDark => _current == Dark;
    public static event Action? Changed;

    public static Color Window => _current.Window;
    public static Color Surface => _current.Surface;
    public static Color Raised => _current.Raised;
    public static Color Hover => _current.Hover;
    public static Color Border => _current.Border;
    public static Color Text => _current.Text;
    public static Color Muted => _current.Muted;
    public static Color OwnBubble => IsDark ? Accents[AccentIndex].DarkBubble : Accents[AccentIndex].LightBubble;
    public static Color OtherBubble => _current.OtherBubble;
    public static Color Pattern => _current.Pattern;

    public static Color Accent => Accents[AccentIndex].Color;
    public static Color AccentHover => ControlPaint.Light(Accent, 0.25f);

    public static readonly Color Success = Color.FromArgb(40, 185, 115);
    public static readonly Color Danger = Color.FromArgb(220, 74, 90);
    public static readonly Color ReadTick = Color.FromArgb(40, 190, 240);

    public static readonly IReadOnlyList<AccentColor> Accents =
    [
        new("Mor", Color.FromArgb(99, 102, 241), Color.FromArgb(68, 66, 170), Color.FromArgb(218, 218, 255)),
        new("Zümrüt", Color.FromArgb(16, 163, 127), Color.FromArgb(14, 98, 82), Color.FromArgb(205, 243, 228)),
        new("Okyanus", Color.FromArgb(37, 132, 235), Color.FromArgb(28, 80, 145), Color.FromArgb(210, 232, 255)),
        new("Turkuaz", Color.FromArgb(8, 150, 170), Color.FromArgb(10, 90, 105), Color.FromArgb(205, 240, 246)),
        new("Gül", Color.FromArgb(225, 70, 130), Color.FromArgb(138, 42, 85), Color.FromArgb(255, 218, 233)),
        new("Gün batımı", Color.FromArgb(232, 112, 45), Color.FromArgb(142, 70, 32), Color.FromArgb(255, 227, 205)),
        new("Kiraz", Color.FromArgb(214, 55, 70), Color.FromArgb(128, 36, 48), Color.FromArgb(255, 217, 220)),
        new("Grafit", Color.FromArgb(100, 112, 135), Color.FromArgb(62, 70, 88), Color.FromArgb(220, 225, 235))
    ];

    public static int AccentIndex { get; private set; }

    public static void Set(bool dark, int accent)
    {
        _current = dark ? Dark : Light;
        AccentIndex = Math.Clamp(accent, 0, Accents.Count - 1);
        Changed?.Invoke();
    }

    public static void Toggle()
    {
        _current = IsDark ? Light : Dark;
        Changed?.Invoke();
    }

    private static readonly Color[] AvatarColors =
    [
        Color.FromArgb(229, 115, 115), Color.FromArgb(240, 160, 75), Color.FromArgb(160, 120, 240),
        Color.FromArgb(70, 175, 115), Color.FromArgb(55, 170, 190), Color.FromArgb(80, 140, 235),
        Color.FromArgb(220, 100, 165), Color.FromArgb(170, 150, 60)
    ];

    /// <summary>Aynı ad her pencerede aynı renk (string.GetHashCode süreçten sürece değiştiği için kullanılmaz).</summary>
    public static Color AvatarColor(string name)
    {
        int hash = 0;
        foreach (char c in name)
            hash = unchecked(hash * 37 + char.ToUpperInvariant(c));
        return AvatarColors[(hash & int.MaxValue) % AvatarColors.Length];
    }

    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics g, Rectangle r, int radius, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath path = RoundedRect(r, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    public static void DrawAvatar(Graphics g, Rectangle r, string name, Font font, string? symbol = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new LinearGradientBrush(r, ControlPaint.Light(AvatarColor(name), 0.3f), AvatarColor(name), 60f);
        g.FillEllipse(brush, r);
        string initial = symbol ?? (name.Length > 0 ? name[..1].ToUpper() : "?");
        TextRenderer.DrawText(g, initial, font, r, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    /// <summary>
    /// Designer'daki kontrolleri türüne ve Tag'ine göre boyar; tema değişince yeniden uygular.
    /// Tag: "surface", "card", "muted".
    /// </summary>
    public static void Apply(Form form)
    {
        void Paint()
        {
            form.BackColor = Window;
            form.ForeColor = Text;
            ApplyChildren(form);
            if (form.IsHandleCreated)
                SetTitleBar(form.Handle);
            form.Invalidate(true);
        }

        Paint();
        form.HandleCreated += (_, _) => SetTitleBar(form.Handle);
        Changed += Paint;
        form.Disposed += (_, _) => Changed -= Paint;
    }

    private static void ApplyChildren(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            switch (c.Tag as string)
            {
                case "surface": c.BackColor = Surface; c.ForeColor = Text; break;
                case "card": c.BackColor = Raised; c.ForeColor = Text; break;
                case "muted": c.ForeColor = Muted; break;
            }

            if (c is TextBoxBase box)
            {
                box.BackColor = Raised;
                box.ForeColor = Text;
            }

            ApplyChildren(c);
        }
    }

    /// <summary>Yerel kaydırma çubuklarını temaya uydurur.</summary>
    public static void UseDarkScrollBars(Control control)
    {
        void Set()
        {
            if (control.IsHandleCreated)
                _ = SetWindowTheme(control.Handle, IsDark ? "DarkMode_Explorer" : "Explorer", null);
        }

        Set();
        control.HandleCreated += (_, _) => Set();
        Changed += Set;
        control.Disposed += (_, _) => Changed -= Set;
    }

    private static void SetTitleBar(IntPtr handle)
    {
        int dark = IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref dark, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string? subIdList);
}
