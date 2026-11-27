using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Models;

public enum ConversationType
{
    General,
    Direct,
    Group
}

/// <summary>Gönderilen mesajın tik durumu.</summary>
public enum DeliveryStatus
{
    Sent,
    Delivered,
    Read
}

public sealed class ChatMessage
{
    public string Id { get; init; } = string.Empty;
    public string Sender { get; init; } = string.Empty;
    public DateTime Time { get; init; } = DateTime.Now;
    public MessageKind Kind { get; init; }
    public bool IsSystem { get; init; }
    public bool IsError { get; init; }
    public bool IsOwn { get; init; }
    public string Text { get; set; } = string.Empty;
    public string? ReplyTo { get; init; }
    public Attachment? File { get; init; }
    public DeliveryStatus Status { get; set; }
    public bool Deleted { get; set; }
    public bool Edited { get; set; }
    public bool ReadReceiptPending { get; set; }

    /// <summary>İndirilmiş (veya gönderilen) dosyanın yerel yolu.</summary>
    public string? LocalPath { get; set; }

    /// <summary>İndirme yüzdesi; indirme yoksa null.</summary>
    public int? Progress { get; set; }

    /// <summary>Kullanıcı adı → tepki emojisi.</summary>
    public Dictionary<string, string> Reactions { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Görünümü etkileyen her değişiklikte artırılır; çizim önbelleği buna bakar.</summary>
    public int Version { get; private set; }

    public void Touch() => Version++;

    /// <summary>Sohbet listesi, alıntı ve dışa aktarım için kısa metin.</summary>
    public string Preview => Deleted ? "🚫 Bu mesaj silindi" : Kind switch
    {
        _ when IsSystem => Text,
        MessageKind.Sticker => "🏷️ Sticker",
        MessageKind.Image => "📷 Fotoğraf",
        MessageKind.Voice => $"🎤 Sesli mesaj ({Duration(File?.Seconds ?? 0)})",
        MessageKind.Video => $"🎬 Video {(File is { Seconds: > 0 } v ? $"({Duration(v.Seconds)})" : "")}".TrimEnd(),
        MessageKind.File => $"📄 {File?.Name}",
        _ => Text
    };

    public static string Duration(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
}

public sealed class Conversation(string key, ConversationType type, string title)
{
    public const string GeneralKey = "all";

    public string Key { get; } = key;
    public ConversationType Type { get; } = type;
    public string Title { get; set; } = title;
    public List<ChatMessage> Messages { get; } = [];
    public int Unread { get; set; }

    // Yalnızca gruplar:
    public string Admin { get; set; } = string.Empty;
    public IReadOnlyList<string> Members { get; set; } = [];
    public bool Active { get; set; } = true;

    public ChatMessage? Last => Messages.Count > 0 ? Messages[^1] : null;

    /// <summary>Protokoldeki hedef: kullanıcı adı, grup kimliği veya boş.</summary>
    public string Target => Type == ConversationType.General ? string.Empty : Key[1..];

    public PacketType MessageType => Type switch
    {
        ConversationType.Direct => PacketType.Private,
        ConversationType.Group => PacketType.Group,
        _ => PacketType.Broadcast
    };

    public static string DirectKey(string user) => "@" + user;
    public static string GroupKey(string id) => "#" + id;
}
