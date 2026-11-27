using YMH219.ChatApp.Forms;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Beklenmeyen hata uygulamayı kapatmasın; kullanıcı bilgilendirilsin.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show(
            $"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}", "YMH219 Chat",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);

        AppearanceStore.Load();
        var context = new ChatAppContext();
        switch (args.FirstOrDefault())
        {
            case "--server": context.Show(new ServerForm()); break;
            case "--client": context.Show(new ClientForm()); break;
            case "--demo": context.StartDemo(); break;
            default: context.Show(new LauncherForm(context)); break;
        }

        Application.Run(context);
    }
}
