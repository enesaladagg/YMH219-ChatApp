namespace YMH219.ChatApp.Controls;

public static class ControlExtensions
{
    /// <summary>
    /// UI iş parçacığı güvenliği: arka plandan gelen çağrıyı BeginInvoke ile arayüze aktarır.
    /// Kapanmış forma erişmeye çalışmaz.
    /// </summary>
    public static void OnUi(this Control control, Action action)
    {
        if (control.IsDisposed || !control.IsHandleCreated)
            return;

        if (!control.InvokeRequired)
        {
            action();
            return;
        }

        try
        {
            control.BeginInvoke(() =>
            {
                if (!control.IsDisposed)
                    action();
            });
        }
        catch (InvalidOperationException)
        {
            // Kontrol, denetim ile çağrı arasında yok edildi.
        }
    }
}
