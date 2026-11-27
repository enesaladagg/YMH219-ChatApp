using System.Text.RegularExpressions;

namespace YMH219.ChatApp.Protocol;

/// <summary>İstemci ve sunucunun ortak uyduğu sınırlar.</summary>
public static partial class ProtocolRules
{
    public const int DefaultPort = 5000;
    public const int MaxMessageLength = 2000;
    public const string ServerName = "Sunucu";

    /// <summary>Tek bir çerçevenin (satırın) azami bayt boyu.</summary>
    public const int MaxLineBytes = 64 * 1024;

    public const long MaxFileBytes = 100 * 1024 * 1024;
    public const long MaxStoredBytes = 500 * 1024 * 1024;

    /// <summary>Dosya parçası; base64 hâli satır sınırının altında kalır.</summary>
    public const int ChunkBytes = 32 * 1024;

    public const int MaxGroupMembers = 32;
    public const int MaxGroupNameLength = 40;
    public const int MaxAboutLength = 80;
    public const int MaxOfflineQueue = 200;

    /// <summary>"Sistem uyarısı yalnız sana" hedefi.</summary>
    public const string NoticeTarget = "!";

    // Boşluk ve virgül yasak: "/w ad mesaj" ve kullanıcı listesi ayrıştırması belirsizleşmesin.
    [GeneratedRegex(@"^[\p{L}\p{Nd}_.\-]{2,20}\z")]
    private static partial Regex UsernamePattern();

    /// <summary>Ad geçerliyse null, değilse kullanıcıya gösterilecek hata döner.</summary>
    public static string? ValidateUsername(string username)
    {
        if (!UsernamePattern().IsMatch(username))
            return "Kullanıcı adı 2-20 karakter olmalı; yalnızca harf, rakam, _ . - kullanılabilir.";

        if (username.Equals(ServerName, StringComparison.OrdinalIgnoreCase) ||
            username.Equals("Sistem", StringComparison.OrdinalIgnoreCase))
            return "Bu kullanıcı adı sisteme ayrılmıştır.";

        return null;
    }
}
