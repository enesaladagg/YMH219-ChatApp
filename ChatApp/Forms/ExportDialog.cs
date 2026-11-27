using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.Forms;

/// <summary>İstemci ve sunucunun ortak "dışa aktar" akışı.</summary>
internal static class ExportDialog
{
    public static void Show(IWin32Window owner, IReadOnlyCollection<ChatLogEntry> entries, string prefix)
    {
        if (entries.Count == 0)
        {
            MessageBox.Show(owner, "Dışa aktarılacak kayıt yok.", "Dışa aktar",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Kayıtları dışa aktar",
            Filter = "Metin dosyası (*.txt)|*.txt|JSON dosyası (*.json)|*.json",
            FileName = $"{prefix}_{DateTime.Now:yyyyMMdd_HHmmss}"
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
            return;

        try
        {
            // Anlık kopya: pencere açıkken gelen mesajlar listeyi değiştirebilir.
            HistoryExporter.Save(dialog.FileName, entries.ToList());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(owner, $"Dosya kaydedilemedi:\n{ex.Message}", "Dışa aktar",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
