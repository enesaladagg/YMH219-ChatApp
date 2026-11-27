using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Services;

/// <summary>İndirilen dosyaların adlandırılması ve güvenli açılması.</summary>
public static class AttachmentCache
{
    // Yalnızca bu uzantılar uygulamadan açılabilir; diğerleri sadece "farklı kaydet" ile alınır.
    private static readonly HashSet<string> Openable = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".mp4", ".mov", ".webm",
        ".mp3", ".wav", ".m4a", ".ogg", ".txt", ".pdf", ".docx", ".xlsx", ".pptx", ".csv"
    };

    private static readonly HashSet<string> Images = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };

    private static readonly HashSet<string> Videos = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mov", ".webm", ".avi", ".mkv" };

    private static readonly string Folder = Path.Combine(Path.GetTempPath(), "YMH219Chat", "client");

    public static MessageKind KindOf(string path)
    {
        string extension = Path.GetExtension(path);
        return Images.Contains(extension) ? MessageKind.Image
            : Videos.Contains(extension) ? MessageKind.Video
            : MessageKind.File;
    }

    public static bool CanOpen(string name) => Openable.Contains(Path.GetExtension(name));

    /// <summary>Karşıdan gelen dosya adı güvenilmez: yol parçaları ve yasak karakterler atılır.</summary>
    public static string SafeName(string name)
    {
        string file = name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
        foreach (char c in Path.GetInvalidFileNameChars())
            file = file.Replace(c, '_');
        // Yön değiştiren Unicode karakterleri uzantıyı gizleyebilir.
        file = new string(file.Where(c => !char.IsControl(c) &&
                                          c is not (>= '‪' and <= '‮') and not (>= '⁦' and <= '⁩'))
            .ToArray()).Trim(' ', '.');
        if (file.Length > 100)
            file = file[..80] + file[^20..];
        return file.Length == 0 ? "dosya" : file;
    }

    public static string PathFor(Attachment attachment)
    {
        Directory.CreateDirectory(Folder);
        string id = new(attachment.Id.Where(char.IsAsciiLetterOrDigit).Take(32).ToArray());
        return Path.Combine(Folder, $"{id}_{SafeName(attachment.Name)}");
    }

    /// <summary>Geçici kayıt dosyaları (ses, kamera, pano) için yeni yol.</summary>
    public static string NewTempPath(string name)
    {
        Directory.CreateDirectory(Folder);
        return Path.Combine(Folder, $"{Guid.NewGuid():N}_{name}");
    }

    /// <summary>Dosyayı "internetten geldi" diye işaretler; Windows ve Office açarken korumalı davranır.</summary>
    public static void MarkAsReceived(string path)
    {
        try
        {
            File.WriteAllText(path + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // NTFS olmayan disklerde desteklenmez.
        }
    }

    public static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / 1024.0 / 1024:0.#} MB"
    };
}
