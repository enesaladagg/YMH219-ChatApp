using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace YMH219.ChatApp.Services;

/// <summary>Sohbet / sunucu kayıtlarını .txt veya .json olarak yazar.</summary>
public static class HistoryExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter() }
    };

    public static string ToText(IEnumerable<ChatLogEntry> entries)
    {
        var builder = new StringBuilder();
        foreach (ChatLogEntry e in entries)
        {
            string who = e.Kind switch
            {
                LogKind.Message => $"{e.Sender}: ",
                LogKind.Private => $"{e.Sender} → {e.Target}: ",
                LogKind.Error => "[Hata] ",
                _ => "[Sistem] "
            };
            // Çok satırlı mesajın devamı girintilenir; böylece sahte bir kayıt satırı gibi görünemez.
            string text = e.Text.ReplaceLineEndings(Environment.NewLine + "    ");
            builder.AppendLine($"[{e.Time:yyyy-MM-dd HH:mm:ss}] {who}{text}");
        }

        return builder.ToString();
    }

    public static string ToJson(IEnumerable<ChatLogEntry> entries) => JsonSerializer.Serialize(entries, JsonOptions);

    /// <summary>Biçim dosya uzantısından anlaşılır.</summary>
    public static void Save(string path, IReadOnlyCollection<ChatLogEntry> entries)
    {
        bool json = Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase);
        File.WriteAllText(path, json ? ToJson(entries) : ToText(entries),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: !json));
    }
}
