using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YMH219.ChatApp.Protocol;

/// <summary>Ağ üzerinden taşınan paketin türü.</summary>
public enum PacketType
{
    /// <summary>İstemci → sunucu: katılma isteği. Sunucu → istemci: onay (Token: aktarım anahtarı).</summary>
    Join,
    /// <summary>Ayrılıyorum / bağlantın kapatılıyor (gerekçe Content'te).</summary>
    Leave,
    /// <summary>Genel odaya mesaj.</summary>
    Broadcast,
    /// <summary>Tek kişiye özel mesaj.</summary>
    Private,
    /// <summary>Sunucu bildirimi. Target: "" genel oda, "#id" grup, "!" yalnız sana uyarı.</summary>
    System,
    /// <summary>Kişi listesi (Users).</summary>
    UserList,

    /// <summary>Grup mesajı (Target: grup kimliği).</summary>
    Group,
    GroupCreate,
    GroupAdd,
    GroupLeave,
    /// <summary>Grubun güncel adı, yöneticisi (Sender) ve üyeleri.</summary>
    GroupInfo,

    Typing,
    /// <summary>Content: "delivered" veya "read".</summary>
    Receipt,
    Reaction,
    Edit,
    Delete,
    /// <summary>"Hakkımda" yazısını günceller.</summary>
    Profile,

    // Dosya aktarımı ayrı bir TCP bağlantısında yapılır.
    Upload,
    Download,
    Chunk,
    Done
}

/// <summary>Bir sohbet mesajının içerik türü.</summary>
public enum MessageKind
{
    Text,
    Sticker,
    Image,
    Voice,
    Video,
    File
}

/// <summary>Sunucuda saklanan dosyanın tanımı.</summary>
public sealed record Attachment(string Id, string Name, long Size, int Seconds = 0);

public sealed record UserInfo(string Name, bool Online, DateTime LastSeen, string About);

/// <summary>
/// Protokolün tek mesaj birimi. Her paket TEK SATIRLIK bir JSON'dur ve '\n' ile biter.
/// JSON, metin içindeki satır sonlarını kaçış dizisine çevirdiği için
/// çerçeve ayracı (gerçek 0x0A baytı) paketin içinde asla geçmez.
/// </summary>
public sealed record ChatPacket
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Varsayılan kodlayıcı base64'teki '+' karakterini 6 bayta şişirir. Çıktı HTML'e gömülmediği
        // için gevşek kodlayıcı güvenlidir; satır sonu ve denetim karakterleri yine kaçışlanır.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    [JsonRequired]
    public PacketType Type { get; init; }

    public string Sender { get; init; } = string.Empty;
    public string Target { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.Now;

    public string? Id { get; init; }
    public MessageKind Kind { get; init; }
    public string? ReplyTo { get; init; }
    public Attachment? File { get; init; }
    public IReadOnlyList<string>? Members { get; init; }
    public IReadOnlyList<UserInfo>? Users { get; init; }
    public string? Token { get; init; }

    public bool IsMessage => Type is PacketType.Broadcast or PacketType.Private or PacketType.Group;

    public string Serialize() => JsonSerializer.Serialize(this, Options);

    /// <summary>Bozuk veya tanınmayan veri istisna fırlatmaz, yalnızca false döner.</summary>
    public static bool TryParse(string line, [NotNullWhen(true)] out ChatPacket? packet)
    {
        packet = null;
        ChatPacket? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<ChatPacket>(line, Options);
        }
        catch (JsonException)
        {
            return false;
        }

        // JSON'da açıkça "null" yazılmış alanlar ve tanımsız enum sayıları reddedilir.
        if (parsed is null || !Enum.IsDefined(parsed.Type) || !Enum.IsDefined(parsed.Kind) ||
            parsed.Sender is null || parsed.Target is null || parsed.Content is null)
            return false;

        packet = parsed;
        return true;
    }

    // ---- Fabrika metotları ----

    public static ChatPacket Join(string username, string? key = null) =>
        new() { Type = PacketType.Join, Sender = username, Token = key };

    public static ChatPacket Leave(string sender, string reason = "") =>
        new() { Type = PacketType.Leave, Sender = sender, Content = reason };

    public static ChatPacket Broadcast(string sender, string content) =>
        new() { Type = PacketType.Broadcast, Sender = sender, Content = content };

    public static ChatPacket Private(string sender, string target, string content) =>
        new() { Type = PacketType.Private, Sender = sender, Target = target, Content = content };

    public static ChatPacket System(string content, string target = "") =>
        new() { Type = PacketType.System, Sender = ProtocolRules.ServerName, Target = target, Content = content };
}
