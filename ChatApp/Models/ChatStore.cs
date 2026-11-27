using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.Models;

/// <summary>Bir paketin depoda yarattığı etki.</summary>
public sealed record StoreChange(Conversation? Conversation = null, ChatMessage? NewMessage = null);

/// <summary>
/// İstemcinin sohbet durumu: gelen paketleri konuşmalara işler. Arayüzü ve ağı tanımaz (test edilebilir);
/// yalnızca UI iş parçacığından kullanılır.
/// </summary>
public sealed class ChatStore
{
    private readonly Dictionary<string, Conversation> _conversations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (Conversation Conversation, ChatMessage Message)> _byId = [];
    private readonly Dictionary<string, UserInfo> _users = new(StringComparer.OrdinalIgnoreCase);

    public ChatStore(string me)
    {
        Me = me;
        General = Add(new Conversation(Conversation.GeneralKey, ConversationType.General, "Genel Oda"));
    }

    public string Me { get; }
    public Conversation General { get; }
    public IReadOnlyCollection<UserInfo> Users => _users.Values;

    private Conversation Add(Conversation conversation) => _conversations[conversation.Key] = conversation;

    public Conversation? Find(string key) => _conversations.GetValueOrDefault(key);

    public UserInfo? User(string name) => _users.GetValueOrDefault(name);

    public ChatMessage? Message(string? id) => id is not null && _byId.TryGetValue(id, out var hit) ? hit.Message : null;

    private bool IsMe(string name) => name.Equals(Me, StringComparison.OrdinalIgnoreCase);

    /// <summary>Genel oda en üstte; sonra son etkinliğe göre sohbetler; sonra henüz yazışılmamış kişiler.</summary>
    public IReadOnlyList<Conversation> Ordered() => _conversations.Values
        .OrderByDescending(c => c.Type == ConversationType.General)
        .ThenByDescending(c => c.Last?.Time ?? DateTime.MinValue)
        .ThenByDescending(c => c.Type == ConversationType.Direct && User(c.Target)?.Online == true)
        .ThenBy(c => c.Title, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    public Conversation Direct(string user)
    {
        string name = User(user)?.Name ?? user;
        return Find(Conversation.DirectKey(name)) ??
               Add(new Conversation(Conversation.DirectKey(name), ConversationType.Direct, name));
    }

    /// <summary>Yeniden bağlanınca gruplar, sunucu bildirene kadar pasiftir.</summary>
    public void ResetPresence()
    {
        _users.Clear();
        foreach (Conversation group in _conversations.Values.Where(c => c.Type == ConversationType.Group))
            group.Active = false;
    }

    public void MarkOffline()
    {
        foreach (UserInfo user in _users.Values.ToList())
            _users[user.Name] = user with { Online = false, LastSeen = DateTime.Now };
    }

    public ChatMessage AddNotice(Conversation conversation, string text, bool error = false)
    {
        var notice = new ChatMessage { IsSystem = true, IsError = error, Text = text, Sender = "Sistem" };
        conversation.Messages.Add(notice);
        return notice;
    }

    /// <param name="packet">Sunucudan gelen paket.</param>
    /// <param name="current">Ekranda açık konuşma (uyarılar oraya yazılır).</param>
    public StoreChange Apply(ChatPacket packet, Conversation current)
    {
        switch (packet.Type)
        {
            case PacketType.Broadcast:
            case PacketType.Private:
            case PacketType.Group:
                return AddMessage(packet);

            case PacketType.System:
                Conversation? room = packet.Target.Length == 0 ? General
                    : packet.Target == ProtocolRules.NoticeTarget ? current
                    : Find(packet.Target);
                if (room is null)
                    return new StoreChange();
                return new StoreChange(room,
                    AddNotice(room, packet.Content, packet.Target == ProtocolRules.NoticeTarget));

            case PacketType.UserList:
                _users.Clear();
                foreach (UserInfo user in packet.Users ?? [])
                {
                    _users[user.Name] = user;
                    if (!IsMe(user.Name))
                        Direct(user.Name);
                }

                return new StoreChange();

            case PacketType.GroupInfo:
                string key = Conversation.GroupKey(packet.Target);
                Conversation group = Find(key) ?? Add(new Conversation(key, ConversationType.Group, packet.Content));
                group.Title = packet.Content;
                group.Admin = packet.Sender;
                group.Members = packet.Members ?? [];
                group.Active = group.Members.Contains(Me, StringComparer.OrdinalIgnoreCase);
                return new StoreChange(group);

            case PacketType.Receipt:
            case PacketType.Reaction:
            case PacketType.Edit:
            case PacketType.Delete:
                return Amend(packet);

            default:
                return new StoreChange();
        }
    }

    private StoreChange AddMessage(ChatPacket packet)
    {
        bool own = IsMe(packet.Sender);
        Conversation? conversation = packet.Type switch
        {
            PacketType.Private => Direct(own ? packet.Target : packet.Sender),
            PacketType.Group => Find(Conversation.GroupKey(packet.Target)),
            _ => General
        };
        if (conversation is null || (packet.Id is not null && _byId.ContainsKey(packet.Id)))
            return new StoreChange();

        var message = new ChatMessage
        {
            Id = packet.Id ?? Guid.NewGuid().ToString("N"),
            Sender = packet.Sender,
            Time = packet.Timestamp,
            Kind = packet.Kind,
            Text = packet.Content,
            ReplyTo = packet.ReplyTo,
            File = packet.File,
            IsOwn = own,
            ReadReceiptPending = !own && packet.Type != PacketType.Broadcast
        };
        conversation.Messages.Add(message);
        _byId[message.Id] = (conversation, message);
        return new StoreChange(conversation, message);
    }

    private StoreChange Amend(ChatPacket packet)
    {
        if (packet.Id is null || !_byId.TryGetValue(packet.Id, out var hit))
            return new StoreChange();

        ChatMessage message = hit.Message;
        switch (packet.Type)
        {
            case PacketType.Receipt:
                DeliveryStatus status = packet.Content == "read" ? DeliveryStatus.Read : DeliveryStatus.Delivered;
                if (status > message.Status)
                    message.Status = status;
                break;
            case PacketType.Reaction:
                if (packet.Content.Length == 0)
                    message.Reactions.Remove(packet.Sender);
                else
                    message.Reactions[packet.Sender] = packet.Content;
                break;
            case PacketType.Edit:
                message.Text = packet.Content;
                message.Edited = true;
                break;
            case PacketType.Delete:
                message.Deleted = true;
                message.Reactions.Clear();
                break;
        }

        message.Touch();
        return new StoreChange(hit.Conversation);
    }

    /// <summary>Dışa aktarım için tüm konuşmalar zaman sırasıyla.</summary>
    public IReadOnlyList<ChatLogEntry> Export(Conversation? only = null) =>
        (only is null ? _conversations.Values : (IEnumerable<Conversation>)[only])
        .SelectMany(c => c.Messages.Select(m => new ChatLogEntry(
            m.Time,
            m.IsSystem ? (m.IsError ? LogKind.Error : LogKind.System)
            : c.Type == ConversationType.General ? LogKind.Message : LogKind.Private,
            m.Sender,
            c.Type == ConversationType.Direct ? (m.IsOwn ? c.Title : Me) : c.Title,
            m.Preview)))
        .OrderBy(e => e.Time)
        .ToList();
}
