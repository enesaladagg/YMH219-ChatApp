using System.Security.Cryptography;
using System.Text;

namespace YMH219.ChatApp.Services;

/// <summary>
/// Cihaz anahtarı: bu bilgisayarda üretilen tek bir gizli değerden her kullanıcı adı için ayrı anahtar türetilir.
/// Parola yerine geçmez; aynı sunucu oturumunda adın başkasınca devralınmasını engeller.
/// </summary>
public static class IdentityStore
{
    private static readonly string SecretPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-ChatApp", "device.key");

    private static readonly Lazy<byte[]> Secret = new(Load);

    public static string KeyFor(string username) => Convert.ToHexString(
        HMACSHA256.HashData(Secret.Value, Encoding.UTF8.GetBytes(username.ToUpperInvariant())));

    private static byte[] Load()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SecretPath)!);
            try
            {
                // CreateNew: aynı anda açılan iki pencereden yalnızca biri yazar.
                using var stream = new FileStream(SecretPath, FileMode.CreateNew, FileAccess.Write);
                stream.Write(RandomNumberGenerator.GetBytes(32));
            }
            catch (IOException) when (File.Exists(SecretPath))
            {
            }

            byte[] secret = File.ReadAllBytes(SecretPath);
            return secret.Length == 32 ? secret : RandomNumberGenerator.GetBytes(32);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return RandomNumberGenerator.GetBytes(32);
        }
    }
}
