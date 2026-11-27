using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.Network;

// Mesaj, grup, onay (tik), tepki, düzenleme ve silme yönlendirmesi.
public sealed partial class ChatServer
{
    private const int MaxMessageRecords = 5000;

    private sealed class Group(string id, string name, string admin)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public string Admin = admin;
        public readonly List<string> Members = [admin];

        public ChatPacket ToPacket() => new()
        {
            Type = PacketType.GroupInfo, Target = Id, Content = Name, Sender = Admin, Members = Members.ToList()
        };
    }

    /// <summary>Tik, tepki, düzenleme ve silme yetkisi için tutulan mesaj kaydı.</summary>
    private sealed class MessageRecord(string sender, PacketType type, MessageKind kind, string target,
        IReadOnlyList<string> recipients)
    {
        public string Sender { get; } = sender;
        public PacketType Type { get; } = type;
        public MessageKind Kind { get; } = kind;
        public string Target { get; } = target;
        public IReadOnlyList<string> Recipients { get; } = recipients;
        public readonly HashSet<string> Delivered = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Read = new(StringComparer.OrdinalIgnoreCase);
        public bool Deleted;

        public bool Involves(string user) => Type == PacketType.Broadcast ||
            Same(user, Sender) || Recipients.Contains(user, StringComparer.OrdinalIgnoreCase);
    }

    private readonly Dictionary<string, Group> _groups = [];
    private readonly Dictionary<string, MessageRecord> _messages = [];
    private readonly Queue<string> _messageOrder = new();

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private void Route(ClientSession session, ChatPacket packet)
    {
        ChatLogEntry? entry = null;
        lock (_gate)
        {
            if (!IsMember(session))
                return; // Atılmış istemcinin yoldaki paketleri işlenmez.

            switch (packet.Type)
            {
                case PacketType.Broadcast or PacketType.Private or PacketType.Group:
                    entry = RouteMessage(session, packet);
                    break;
                case PacketType.GroupCreate: entry = CreateGroup(session, packet); break;
                case PacketType.GroupAdd: AddToGroup(session, packet); break;
                case PacketType.GroupLeave: LeaveGroup(session, packet); break;
                case PacketType.Typing: RelayTyping(session, packet); break;
                case PacketType.Receipt: ApplyReceipt(session, packet); break;
                case PacketType.Reaction or PacketType.Edit or PacketType.Delete: AmendMessage(session, packet); break;
                case PacketType.Profile: UpdateProfile(session, packet); break;
            }
        }

        if (entry is not null)
        {
            Logged?.Invoke(entry);
            ClientsChanged?.Invoke();
        }
    }

    private static void Notice(ClientSession session, string text) =>
        session.Enqueue(ChatPacket.System(text, ProtocolRules.NoticeTarget));

    // Çevrimiçiyse kuyruğuna, değilse hesabının bekleyen kutusuna koyar.
    private void Deliver(string user, ChatPacket packet)
    {
        if (_clients.TryGetValue(user, out ClientSession? session))
        {
            session.Enqueue(packet);
        }
        else if (_accounts.TryGetValue(user, out Account? account))
        {
            account.Offline.Enqueue(packet);
            while (account.Offline.Count > ProtocolRules.MaxOfflineQueue)
                account.Offline.Dequeue();
        }
    }

    private ChatLogEntry? RouteMessage(ClientSession session, ChatPacket packet)
    {
        string content = packet.Content.Trim();
        if (content.Length > ProtocolRules.MaxMessageLength)
        {
            Notice(session, $"Mesaj en fazla {ProtocolRules.MaxMessageLength} karakter olabilir.");
            return null;
        }

        FileStore.StoredFile? file = null;
        if (packet.File is not null)
        {
            file = _files.Find(packet.File.Id);
            if (file is null || !file.CanRead(session.Username) || packet.Kind == MessageKind.Text)
            {
                Notice(session, "Dosya sunucuda bulunamadı.");
                return null;
            }
        }
        else if (packet.Kind is not (MessageKind.Text or MessageKind.Sticker) || content.Length == 0)
        {
            return null;
        }

        string target = string.Empty;
        List<string> recipients;
        if (packet.Type == PacketType.Private)
        {
            if (!_accounts.TryGetValue(packet.Target, out Account? other))
            {
                Notice(session, $"\"{packet.Target}\" adlı bir kullanıcı yok.");
                return null;
            }

            if (Same(other.Name, session.Username))
            {
                Notice(session, "Kendinize özel mesaj gönderemezsiniz.");
                return null;
            }

            target = other.Name;
            recipients = [other.Name];
        }
        else if (packet.Type == PacketType.Group)
        {
            if (!_groups.TryGetValue(packet.Target, out Group? group) || !group.Members.Contains(session.Username))
            {
                Notice(session, "Bu grubun üyesi değilsiniz.");
                return null;
            }

            target = group.Id;
            recipients = group.Members.Where(m => !Same(m, session.Username)).ToList();
        }
        else
        {
            recipients = [];
        }

        // Kimlik, gönderen, zaman ve dosya bilgisi SUNUCUDA belirlenir (taklit edilemez).
        string id = Guid.NewGuid().ToString("N");
        var message = new ChatPacket
        {
            Type = packet.Type,
            Id = id,
            Sender = session.Username,
            Target = target,
            Content = content,
            Kind = packet.Kind,
            ReplyTo = packet.ReplyTo is { } reply && _messages.TryGetValue(reply, out MessageRecord? quoted) &&
                      quoted.Involves(session.Username) ? reply : null,
            File = file is null ? null : file.Info with { Seconds = Math.Clamp(packet.File!.Seconds, 0, 3600) }
        };

        _messages[id] = new MessageRecord(session.Username, packet.Type, packet.Kind, target, recipients);
        _messageOrder.Enqueue(id);
        while (_messageOrder.Count > MaxMessageRecords)
            _messages.Remove(_messageOrder.Dequeue());

        if (packet.Type == PacketType.Broadcast)
        {
            file?.Grant(["*"]);
            SendToAll(message);
        }
        else
        {
            file?.Grant(recipients);
            foreach (string recipient in recipients)
                Deliver(recipient, message);
            session.Enqueue(message); // Gönderene de yankılanır (tek tik).
        }

        session.CountMessage();
        Interlocked.Increment(ref _totalMessages);

        string summary = message.Kind == MessageKind.Text ? content : $"[{message.Kind}]";
        return packet.Type switch
        {
            PacketType.Broadcast => new ChatLogEntry(DateTime.Now, LogKind.Message, session.Username, "", summary),
            // Gizlilik: özel ve grup mesajlarının içeriği sunucu günlüğüne yazılmaz.
            PacketType.Private => new ChatLogEntry(DateTime.Now, LogKind.Private, session.Username, target, "(özel mesaj)"),
            _ => new ChatLogEntry(DateTime.Now, LogKind.Private, session.Username, _groups[target].Name, "(grup mesajı)")
        };
    }

    private List<string> KnownNames(IReadOnlyList<string>? names) => (names ?? [])
        .Where(n => n is not null && _accounts.ContainsKey(n))
        .Select(n => _accounts[n].Name)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    private void PublishGroup(Group group, string notice)
    {
        ChatPacket info = group.ToPacket();
        foreach (string member in group.Members)
        {
            Deliver(member, info);
            Deliver(member, ChatPacket.System(notice, "#" + group.Id));
        }
    }

    private ChatLogEntry? CreateGroup(ClientSession session, ChatPacket packet)
    {
        string name = packet.Content.ReplaceLineEndings(" ").Trim();
        List<string> members = KnownNames(packet.Members).Where(m => !Same(m, session.Username)).ToList();
        if (name.Length is 0 or > ProtocolRules.MaxGroupNameLength || members.Count == 0 ||
            members.Count >= ProtocolRules.MaxGroupMembers)
        {
            Notice(session, "Grup için bir ad ve en az bir üye gerekli.");
            return null;
        }

        var group = new Group(Guid.NewGuid().ToString("N")[..12], name, session.Username);
        group.Members.AddRange(members);
        _groups[group.Id] = group;
        PublishGroup(group, $"{session.Username} \"{name}\" grubunu oluşturdu");
        return new ChatLogEntry(DateTime.Now, LogKind.System, ProtocolRules.ServerName, "",
            $"{session.Username} \"{name}\" grubunu kurdu ({group.Members.Count} üye)");
    }

    private void AddToGroup(ClientSession session, ChatPacket packet)
    {
        if (!_groups.TryGetValue(packet.Target, out Group? group) || !Same(group.Admin, session.Username))
        {
            Notice(session, "Yalnızca grup yöneticisi üye ekleyebilir.");
            return;
        }

        List<string> added = KnownNames(packet.Members)
            .Where(m => !group.Members.Contains(m))
            .Take(ProtocolRules.MaxGroupMembers - group.Members.Count)
            .ToList();
        if (added.Count == 0)
            return;

        group.Members.AddRange(added);
        PublishGroup(group, $"{session.Username}, {string.Join(", ", added)} kişisini ekledi");
    }

    private void LeaveGroup(ClientSession session, ChatPacket packet)
    {
        if (!_groups.TryGetValue(packet.Target, out Group? group) || !group.Members.Remove(session.Username))
            return;

        session.Enqueue(group.ToPacket()); // Üye listesinde kendisi yok: istemci gruptan çıktığını anlar.
        if (group.Members.Count == 0)
        {
            _groups.Remove(group.Id);
            return;
        }

        if (Same(group.Admin, session.Username))
            group.Admin = group.Members[0];
        PublishGroup(group, $"{session.Username} gruptan ayrıldı");
    }

    private void RelayTyping(ClientSession session, ChatPacket packet)
    {
        var typing = new ChatPacket { Type = PacketType.Typing, Sender = session.Username, Target = packet.Target };
        if (packet.Target.Length == 0)
        {
            foreach (ClientSession other in _clients.Values.Where(s => s != session))
                other.Enqueue(typing);
        }
        else if (packet.Target.StartsWith('#'))
        {
            if (!_groups.TryGetValue(packet.Target[1..], out Group? group) || !group.Members.Contains(session.Username))
                return;
            foreach (string member in group.Members.Where(m => !Same(m, session.Username)))
                if (_clients.TryGetValue(member, out ClientSession? other))
                    other.Enqueue(typing);
        }
        else if (_clients.TryGetValue(packet.Target, out ClientSession? other))
        {
            other.Enqueue(typing);
        }
    }

    // Gri çift tik: herkese ulaştı. Mavi: herkes okudu.
    private void ApplyReceipt(ClientSession session, ChatPacket packet)
    {
        if (packet.Id is null || !_messages.TryGetValue(packet.Id, out MessageRecord? record) ||
            !record.Recipients.Contains(session.Username, StringComparer.OrdinalIgnoreCase))
            return;

        record.Delivered.Add(session.Username);
        if (packet.Content == "read")
            record.Read.Add(session.Username);

        string? status = record.Read.Count >= record.Recipients.Count ? "read"
            : record.Delivered.Count >= record.Recipients.Count ? "delivered" : null;
        if (status is not null)
            Deliver(record.Sender, new ChatPacket { Type = PacketType.Receipt, Id = packet.Id, Content = status });
    }

    private void AmendMessage(ClientSession session, ChatPacket packet)
    {
        if (packet.Id is null || !_messages.TryGetValue(packet.Id, out MessageRecord? record) ||
            record.Deleted || !record.Involves(session.Username))
            return;

        string content = packet.Content.Trim();
        bool own = Same(record.Sender, session.Username);
        switch (packet.Type)
        {
            case PacketType.Reaction when content.Length > 16:
            case PacketType.Edit when !own || record.Kind != MessageKind.Text ||
                                      content.Length is 0 or > ProtocolRules.MaxMessageLength:
            case PacketType.Delete when !own:
                return;
        }

        if (packet.Type == PacketType.Delete)
            record.Deleted = true;

        var change = new ChatPacket { Type = packet.Type, Id = packet.Id, Sender = session.Username, Content = content };
        if (record.Type == PacketType.Broadcast)
        {
            SendToAll(change);
            return;
        }

        Deliver(record.Sender, change);
        foreach (string recipient in record.Recipients)
            Deliver(recipient, change);
    }

    private void UpdateProfile(ClientSession session, ChatPacket packet)
    {
        string about = packet.Content.ReplaceLineEndings(" ").Trim();
        if (about.Length > ProtocolRules.MaxAboutLength || !_accounts.TryGetValue(session.Username, out Account? account))
            return;

        account.About = about;
        SendUserList();
    }
}
