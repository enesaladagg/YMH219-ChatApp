using System.Net;
using YMH219.ChatApp.Forms;
using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp;

/// <summary>Birden çok pencereyi yönetir; uygulama ancak SON pencere kapanınca sonlanır.</summary>
public sealed class ChatAppContext : ApplicationContext
{
    private int _openForms;

    public void Show(Form form)
    {
        _openForms++;
        form.FormClosed += (_, _) =>
        {
            if (--_openForms == 0)
                ExitThread();
        };
        form.Show();
    }

    /// <summary>Tek tıkla test: yerel sunucu + otomatik bağlanan iki istemci.</summary>
    public void StartDemo()
    {
        var server = new ServerForm();
        Show(server);

        // Yalnızca loopback: güvenlik duvarı sorusu çıkmaz. Port doluysa boş bir port seçilir.
        if (!server.StartServer(ProtocolRules.DefaultPort, IPAddress.Loopback) &&
            !server.StartServer(0, IPAddress.Loopback))
            return;

        var first = new ClientForm("Enes", server.Port, autoConnect: true);
        var second = new ClientForm("Ayşe", server.Port, autoConnect: true);
        Show(first);
        Show(second);
        Arrange(server, first, second);
    }

    private static void Arrange(params Form[] forms)
    {
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int stepX = Math.Max(0, (area.Width - forms[^1].Width) / Math.Max(1, forms.Length - 1));
        for (int i = 0; i < forms.Length; i++)
        {
            forms[i].StartPosition = FormStartPosition.Manual;
            forms[i].Location = new Point(
                area.Left + Math.Min(i * stepX, Math.Max(0, area.Width - forms[i].Width)),
                area.Top + Math.Min(i * 40, Math.Max(0, area.Height - forms[i].Height)));
        }

        forms[^1].Activate();
    }
}
