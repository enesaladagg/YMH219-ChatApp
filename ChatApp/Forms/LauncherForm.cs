using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

/// <summary>Başlangıç seçici: sunucu, istemci veya tek tıkla test.</summary>
public partial class LauncherForm : Form
{
    private readonly ChatAppContext _context;

    public LauncherForm(ChatAppContext context)
    {
        _context = context;
        InitializeComponent();
        Theme.Apply(this);
    }

    private void DemoButton_Click(object? sender, EventArgs e) => _context.StartDemo();

    private void ServerButton_Click(object? sender, EventArgs e) => _context.Show(new ServerForm());

    private void ClientButton_Click(object? sender, EventArgs e) => _context.Show(new ClientForm());
}
