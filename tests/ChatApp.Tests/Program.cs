// Harici test kütüphanesi gerektirmeyen uçtan uca testler: gerçek soketler, loopback üzerinde.
// Çalıştırma: dotnet run --project tests/ChatApp.Tests

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Rendering;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;

int passed = 0, failed = 0;

async Task Test(string name, Func<Task> body)
{
    try
    {
        await body().WaitAsync(TimeSpan.FromSeconds(30));
        passed++;
        Console.WriteLine($"  GEÇTİ  {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"  KALDI  {name}: {ex.Message}");
    }
}

static void Check(bool condition, string what)
{
    if (!condition)
        throw new Exception(what);
}

static ChatServer NewServer()
{
    var server = new ChatServer();
    server.Start(0, IPAddress.Loopback);
    return server;
}

static async Task Until(Func<bool> condition, string what)
{
    for (int i = 0; i < 300 && !condition(); i++)
        await Task.Delay(20);
    Check(condition(), what);
}

await Test("Serileştirme: Türkçe karakter ve satır sonu tek satırda korunur", () =>
{
    string line = ChatPacket.Broadcast("Ayşe", "ğüşıöç\nikinci satır").Serialize();
    Check(!line.Contains('\n'), "pakette ham satır sonu var");
    Check(ChatPacket.TryParse(line, out ChatPacket? p) && p.Content == "ğüşıöç\nikinci satır", "içerik bozuldu");
    return Task.CompletedTask;
});

await Test("Ayrıştırma: bozuk veri reddedilir", () =>
{
    foreach (string bad in new[] { "", "x", "{}", "null", "{\"type\":99}", "{\"type\":\"Join\",\"sender\":null}" })
        Check(!ChatPacket.TryParse(bad, out _), $"kabul edildi: {bad}");
    return Task.CompletedTask;
});

await Test("Çerçeveleme: bayt bayt bölünmüş ve yapışık gelen paketler ayrılır", async () =>
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    using var raw = new TcpClient { NoDelay = true };
    await raw.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
    using var connection = new PacketConnection(await listener.AcceptTcpClientAsync());
    listener.Stop();
    NetworkStream stream = raw.GetStream();

    // 1) Tek paket, bayt bayt (UTF-8 çok baytlı karakterler de bölünür).
    byte[] one = Encoding.UTF8.GetBytes(ChatPacket.Broadcast("a", "çöğüş €").Serialize() + "\n");
    Task<ChatPacket?> read = connection.ReadAsync(CancellationToken.None);
    foreach (byte b in one)
        await stream.WriteAsync(new[] { b });
    Check((await read)?.Content == "çöğüş €", "bölünmüş paket bozuldu");

    // 2) 200 paket tek yazmada; araya bozuk satır.
    var glued = new StringBuilder("bu json değil\n");
    for (int i = 0; i < 200; i++)
        glued.Append(ChatPacket.Broadcast("a", $"m{i}").Serialize()).Append('\n');
    await stream.WriteAsync(Encoding.UTF8.GetBytes(glued.ToString()));
    for (int i = 0; i < 200; i++)
        Check((await connection.ReadAsync(CancellationToken.None))?.Content == $"m{i}", $"{i}. paket kayıp");
});

await Test("Çerçeveleme: satır sonu olmayan dev veri bağlantıyı keser", async () =>
{
    await using ChatServer server = NewServer();
    using var raw = new TcpClient();
    await raw.ConnectAsync(IPAddress.Loopback, server.Port);
    try
    {
        await raw.GetStream().WriteAsync(new byte[ProtocolRules.MaxLineBytes * 2]);
        Check(await raw.GetStream().ReadAsync(new byte[1]) == 0, "sunucu bağlantıyı kapatmadı");
    }
    catch (IOException)
    {
        // RST ile kapanması da beklenen sonuç.
    }
});

await Test("Katılım, kullanıcı listesi ve genel mesaj", async () =>
{
    await using ChatServer server = NewServer();
    using var a = await Peer.Join(server, "Ali");
    using var b = await Peer.Join(server, "Veli");

    await a.Next(p => p.Type == PacketType.UserList && p.Users!.Count(u => u.Online) == 2);
    await a.Client.SendMessageAsync("selam");
    ChatPacket got = await b.Next(p => p.Type == PacketType.Broadcast);
    Check(got is { Sender: "Ali", Content: "selam" }, "mesaj hatalı");
    await a.Next(p => p.Type == PacketType.Broadcast);
    await Until(() => server.GetClients().Single(c => c.Username == "Ali").MessageCount == 1, "mesaj sayacı");
});

await Test("Aynı ad (büyük/küçük harf farkı dahil) ve geçersiz ad reddedilir", async () =>
{
    await using ChatServer server = NewServer();
    using var a = await Peer.Join(server, "Ali");
    foreach (string name in new[] { "ali", "a b", "x", "Sunucu" })
    {
        using var other = new ChatClientService();
        try
        {
            await other.ConnectAsync("127.0.0.1", server.Port, name, key: Peer.KeyFor(name));
            throw new Exception($"kabul edildi: {name}");
        }
        catch (ChatConnectionException ex)
        {
            Check(ex.Message.Length > 0, "boş hata iletisi");
        }
    }

    Check(server.GetClients().Count == 1, "reddedilen istemci listede");
});

await Test("Özel mesaj yalnızca hedefe ve gönderene gider; günlük içeriği saklamaz", async () =>
{
    await using ChatServer server = NewServer();
    var logs = new List<ChatLogEntry>();
    server.Logged += e => { lock (logs) logs.Add(e); };
    using var a = await Peer.Join(server, "Ali");
    using var b = await Peer.Join(server, "Veli");
    using var c = await Peer.Join(server, "Can");

    await a.Client.SendPrivateAsync("veli", "gizli");
    Check((await b.Next(p => p.Type == PacketType.Private)).Content == "gizli", "hedef alamadı");
    Check((await a.Next(p => p.Type == PacketType.Private)).Target == "Veli", "yankı yok");
    await a.Client.SendMessageAsync("sıra işareti");
    ChatPacket first = await c.Next(p => p.Type is PacketType.Private or PacketType.Broadcast);
    Check(first.Type == PacketType.Broadcast, "üçüncü kişi özel mesajı gördü");
    lock (logs)
        Check(logs.All(e => !e.Text.Contains("gizli")), "sunucu günlüğünde özel içerik");

    await a.Client.SendPrivateAsync("Yok", "x");
    await a.Next(p => p.Type == PacketType.System && p.Content.Contains("kullanıcı yok"));
});

await Test("Sunucu gönderen adını kendisi yazar (taklit engeli)", async () =>
{
    await using ChatServer server = NewServer();
    using var watcher = await Peer.Join(server, "Ali");
    using var raw = new TcpClient();
    await raw.ConnectAsync(IPAddress.Loopback, server.Port);
    using var connection = new PacketConnection(raw);
    await connection.WriteAsync(ChatPacket.Join("Kotu"), CancellationToken.None);
    await connection.ReadAsync(CancellationToken.None);
    await connection.WriteAsync(ChatPacket.Broadcast("Ali", "sahte"), CancellationToken.None);
    Check((await watcher.Next(p => p.Type == PacketType.Broadcast)).Sender == "Kotu", "ad taklit edildi");
});

await Test("Temiz ayrılış ve ani kopma (RST): sunucu ayakta, 'ayrıldı' tam bir kez", async () =>
{
    await using ChatServer server = NewServer();
    using var watcher = await Peer.Join(server, "Ali");

    using var polite = await Peer.Join(server, "Ahmet");
    await polite.Client.DisconnectAsync();
    await watcher.Next(p => p.Content == "Ahmet ayrıldı");

    var raw = new TcpClient();
    await raw.ConnectAsync(IPAddress.Loopback, server.Port);
    var connection = new PacketConnection(raw);
    await connection.WriteAsync(ChatPacket.Join("Kopan"), CancellationToken.None);
    await connection.ReadAsync(CancellationToken.None);
    raw.Client.LingerState = new LingerOption(true, 0);
    raw.Client.Close();

    await watcher.Next(p => p.Content == "Kopan ayrıldı");
    await Until(() => server.GetClients().Count == 1, "liste temizlenmedi");

    await watcher.Client.SendMessageAsync("hâlâ çalışıyor");
    ChatPacket next = await watcher.Next(p => p.Type == PacketType.Broadcast || p.Content.EndsWith("ayrıldı"));
    Check(next.Type == PacketType.Broadcast, "'ayrıldı' iki kez gönderildi");
});

await Test("Kick: atılan istemci gerekçeyi alır, diğerleri bilgilendirilir", async () =>
{
    await using ChatServer server = NewServer();
    using var a = await Peer.Join(server, "Ali");
    using var b = await Peer.Join(server, "Veli");

    Check(await server.KickAsync("Veli"), "kick false döndü");
    Check((await b.Reason()).Contains("yöneticisi"), "gerekçe gelmedi");
    Check(!b.Client.IsConnected, "istemci hâlâ bağlı görünüyor");
    await a.Next(p => p.Content == "Veli sunucudan çıkarıldı");
    Check(!await server.KickAsync("Veli"), "olmayan kullanıcı atıldı");
});

await Test("Duyuru, sunucu kapanışı ve aynı portta yeniden başlatma", async () =>
{
    ChatServer server = NewServer();
    int port = server.Port;
    using var a = await Peer.Join(server, "Ali");

    server.Announce("bakım");
    await a.Next(p => p.Type == PacketType.System && p.Content.Contains("bakım"));

    await server.StopAsync();
    Check((await a.Reason()).Contains("kapatıldı"), "kapanış gerekçesi gelmedi");

    server.Start(port, IPAddress.Loopback);
    using var again = await Peer.Join(server, "Ali");
    await server.StopAsync();
});

await Test("Sunucu yokken bağlanma anlaşılır hata verir", async () =>
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int port = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();

    using var client = new ChatClientService();
    try
    {
        await client.ConnectAsync("127.0.0.1", port, "Ali", key: "k");
        throw new Exception("bağlandı");
    }
    catch (ChatConnectionException)
    {
        Check(!client.IsConnected, "durum hatalı");
    }
});

await Test("Yük: 8 istemci aynı anda 50'şer mesaj; kayıp ve karışma yok", async () =>
{
    await using ChatServer server = NewServer();
    var peers = new List<Peer>();
    for (int i = 0; i < 8; i++)
        peers.Add(await Peer.Join(server, $"user{i}"));

    // Alıcı tarafın kuyruğu dolmasın diye gönderim istemci başına kısa aralıklarla yapılır.
    await Task.WhenAll(peers.Select((peer, i) => Task.Run(async () =>
    {
        for (int n = 0; n < 50; n++)
        {
            await peer.Client.SendMessageAsync($"{i}:{n}");
            await Task.Delay(5);
        }
    })));

    foreach (Peer peer in peers)
    {
        var next = new int[8];
        for (int k = 0; k < 400; k++)
        {
            string[] parts = (await peer.Next(p => p.Type == PacketType.Broadcast)).Content.Split(':');
            int sender = int.Parse(parts[0]);
            Check(int.Parse(parts[1]) == next[sender]++, "sıra bozuldu");
        }
    }

    peers.ForEach(p => p.Dispose());
});

await Test("/w komutu ve dışa aktarım", () =>
{
    Check(ChatCommand.Parse("/w Ali merhaba dünya") is { Target: "Ali", Text: "merhaba dünya" }, "/w");
    Check(ChatCommand.Parse("/w Ali").Error is not null, "eksik /w");
    Check(ChatCommand.Parse("/web adresi") is { Target: null, Error: null }, "/web özel mesaj sanıldı");
    Check(ChatCommand.Parse(" selam ") is { Target: null, Text: "selam" }, "genel");

    ChatLogEntry[] entries = [new(new DateTime(2026, 1, 2, 3, 4, 5), LogKind.Message, "Ali", "", "satır1\nsatır2")];
    Check(HistoryExporter.ToText(entries).StartsWith("[2026-01-02 03:04:05] Ali: satır1"), "txt biçimi");
    using JsonDocument json = JsonDocument.Parse(HistoryExporter.ToJson(entries));
    Check(json.RootElement[0].GetProperty("sender").GetString() == "Ali", "json biçimi");
    return Task.CompletedTask;
});

await Test("Grup: kurma, mesaj, üye ekleme, ayrılma; üye olmayan göremez ve yazamaz", async () =>
{
    await using ChatServer server = NewServer();
    using var ali = await Peer.Join(server, "Ali");
    using var veli = await Peer.Join(server, "Veli");
    using var can = await Peer.Join(server, "Can");

    await ali.Client.SendAsync(new ChatPacket { Type = PacketType.GroupCreate, Content = "Ödev", Members = ["veli", "Hayalet"] });
    ChatPacket info = await veli.Next(p => p.Type == PacketType.GroupInfo);
    Check(info.Members!.SequenceEqual(["Ali", "Veli"]) && info.Sender == "Ali", "üye listesi");

    var message = new ChatPacket { Type = PacketType.Group, Target = info.Target, Content = "gizli plan" };
    await ali.Client.SendAsync(message);
    Check((await veli.Next(p => p.Type == PacketType.Group)).Content == "gizli plan", "grup mesajı gelmedi");
    await can.Client.SendAsync(message);
    await can.Next(p => p.Type == PacketType.System && p.Content.Contains("üyesi değilsiniz"));

    await veli.Client.SendAsync(new ChatPacket { Type = PacketType.GroupAdd, Target = info.Target, Members = ["Can"] });
    await veli.Next(p => p.Content.Contains("Yalnızca grup yöneticisi"));
    await ali.Client.SendAsync(new ChatPacket { Type = PacketType.GroupAdd, Target = info.Target, Members = ["Can"] });
    ChatPacket joined = await can.Next(p => p.Type is PacketType.GroupInfo or PacketType.Group);
    Check(joined.Type == PacketType.GroupInfo && joined.Members!.Count == 3, "yeni üye eski mesajı gördü veya eklenmedi");

    await ali.Client.SendAsync(new ChatPacket { Type = PacketType.GroupLeave, Target = info.Target });
    ChatPacket after = await veli.Next(p => p.Type == PacketType.GroupInfo && !p.Members!.Contains("Ali"));
    Check(after.Sender == "Veli", "yöneticilik devredilmedi");
});

await Test("Tikler, tepki, düzenleme, silme ve yetkiler", async () =>
{
    await using ChatServer server = NewServer();
    using var ali = await Peer.Join(server, "Ali");
    using var veli = await Peer.Join(server, "Veli");
    using var can = await Peer.Join(server, "Can");

    await ali.Client.SendPrivateAsync("Veli", "ilk hâli");
    string id = (await veli.Next(p => p.Type == PacketType.Private)).Id!;

    await can.Client.SendAsync(new ChatPacket { Type = PacketType.Receipt, Id = id, Content = "read" });
    await veli.Client.SendAsync(new ChatPacket { Type = PacketType.Receipt, Id = id, Content = "delivered" });
    Check((await ali.Next(p => p.Type == PacketType.Receipt)).Content == "delivered", "iletildi tiki");
    await veli.Client.SendAsync(new ChatPacket { Type = PacketType.Receipt, Id = id, Content = "read" });
    Check((await ali.Next(p => p.Type == PacketType.Receipt)).Content == "read", "okundu tiki");

    await veli.Client.SendAsync(new ChatPacket { Type = PacketType.Reaction, Id = id, Content = "👍" });
    Check((await ali.Next(p => p.Type == PacketType.Reaction)).Content == "👍", "tepki");

    // Başkasının mesajını düzenleme / silme yok sayılır; sahibininki uygulanır.
    await veli.Client.SendAsync(new ChatPacket { Type = PacketType.Edit, Id = id, Content = "hack" });
    await can.Client.SendAsync(new ChatPacket { Type = PacketType.Delete, Id = id });
    await ali.Client.SendAsync(new ChatPacket { Type = PacketType.Edit, Id = id, Content = "düzeltildi" });
    ChatPacket change = await veli.Next(p => p.Type is PacketType.Edit or PacketType.Delete);
    Check(change is { Type: PacketType.Edit, Content: "düzeltildi", Sender: "Ali" }, "yetkisiz değişiklik");
    await ali.Client.SendAsync(new ChatPacket { Type = PacketType.Delete, Id = id });
    await veli.Next(p => p.Type == PacketType.Delete);
});

await Test("Dosya: yükleme, indirme (bayt bayt aynı), erişim izni ve boyut sınırı", async () =>
{
    await using ChatServer server = NewServer();
    using var ali = await Peer.Join(server, "Ali");
    using var veli = await Peer.Join(server, "Veli");
    using var can = await Peer.Join(server, "Can");

    string folder = Directory.CreateTempSubdirectory("ymh-test").FullName;
    try
    {
        string source = Path.Combine(folder, "veri.bin"), copy = Path.Combine(folder, "kopya.bin");
        var data = new byte[3 * 1024 * 1024 + 123];
        new Random(7).NextBytes(data);
        data.AsSpan(0, 100_000).Fill(0xFB); // base64 hâli baştan sona '+' ve '/' olan en kötü durum
        await File.WriteAllBytesAsync(source, data);

        Attachment uploaded = await ali.Client.UploadAsync(source, "..\\..\\kötü<ad>.bin");
        Check(!uploaded.Name.Contains('\\') && !uploaded.Name.Contains('<'), "ad temizlenmedi: " + uploaded.Name);

        try
        {
            await veli.Client.DownloadAsync(uploaded, copy);
            throw new Exception("paylaşılmadan indirildi");
        }
        catch (ChatConnectionException) { }

        await ali.Client.SendAsync(new ChatPacket
        {
            Type = PacketType.Private, Target = "Veli", Kind = MessageKind.File,
            File = uploaded with { Name = "sahte.exe", Size = 1 }
        });
        ChatPacket got = await veli.Next(p => p.Type == PacketType.Private);
        Check(got.File!.Name == uploaded.Name && got.File.Size == data.Length, "istemci dosya bilgisini değiştirebildi");
        await veli.Client.DownloadAsync(got.File, copy);
        Check((await File.ReadAllBytesAsync(copy)).AsSpan().SequenceEqual(data), "içerik bozuldu");

        try
        {
            await can.Client.DownloadAsync(got.File, Path.Combine(folder, "can.bin"));
            throw new Exception("üçüncü kişi indirdi");
        }
        catch (ChatConnectionException) { }

        await can.Client.SendAsync(new ChatPacket { Type = PacketType.Broadcast, Kind = MessageKind.File, File = got.File });
        await can.Next(p => p.Content.Contains("bulunamadı"));

        using (var big = File.Create(source))
            big.SetLength(ProtocolRules.MaxFileBytes + 1);
        try
        {
            await ali.Client.UploadAsync(source, "dev.bin");
            throw new Exception("boyut sınırı aşıldı");
        }
        catch (ChatConnectionException) { }

        Check(server.GetClients().Count == 3, "aktarım bağlantıları listeye karıştı");
    }
    finally
    {
        Directory.Delete(folder, true);
    }
});

await Test("Dosya: yazmak için hâlâ açık olan dosya (kamera kaydı gibi) gönderilebilir", async () =>
{
    await using ChatServer server = NewServer();
    using var ali = await Peer.Join(server, "Ali");
    string path = Path.GetTempFileName();
    try
    {
        using var writer = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        writer.Write(new byte[200_000]);
        writer.Flush();
        Attachment uploaded = await ali.Client.UploadAsync(path, "kayit.mp4");
        Check(uploaded.Size == 200_000, "boyut");
    }
    finally
    {
        File.Delete(path);
    }
});

await Test("Çevrimdışı kişiye mesaj dönünce teslim edilir; adı başka cihaz alamaz", async () =>
{
    await using ChatServer server = NewServer();
    using var ali = await Peer.Join(server, "Ali");
    var veli = await Peer.Join(server, "Veli");
    await veli.Client.DisconnectAsync();
    await ali.Next(p => p.Content == "Veli ayrıldı");
    await ali.Client.SendPrivateAsync("Veli", "sonra oku");
    await ali.Next(p => p.Type == PacketType.Private);

    using var thief = new ChatClientService();
    try
    {
        await thief.ConnectAsync("127.0.0.1", server.Port, "Veli", key: "başka");
        throw new Exception("ad devralındı");
    }
    catch (ChatConnectionException ex)
    {
        Check(ex.Message.Contains("başka bir cihaza"), ex.Message);
    }

    using var back = await Peer.Join(server, "Veli");
    Check((await back.Next(p => p.Type == PacketType.Private)).Content == "sonra oku", "bekleyen mesaj gelmedi");
});

await Test("İstemci deposu: paketler konuşmalara işlenir", () =>
{
    var store = new ChatStore("Ali");
    store.Apply(new ChatPacket { Type = PacketType.UserList, Users = [new("Ali", true, DateTime.Now, ""), new("Veli", true, DateTime.Now, "")] }, store.General);
    StoreChange change = store.Apply(new ChatPacket { Type = PacketType.Private, Sender = "Veli", Target = "Ali", Content = "😀", Id = "1" }, store.General);
    Check(change.Conversation!.Title == "Veli" && change.NewMessage is { IsOwn: false, ReadReceiptPending: true }, "özel mesaj");
    store.Apply(new ChatPacket { Type = PacketType.Reaction, Id = "1", Sender = "Ali", Content = "❤️" }, store.General);
    store.Apply(new ChatPacket { Type = PacketType.Delete, Id = "1", Sender = "Veli" }, store.General);
    Check(store.Message("1") is { Deleted: true, Reactions.Count: 0 }, "silme");
    store.Apply(new ChatPacket { Type = PacketType.GroupInfo, Target = "g", Content = "G", Sender = "Veli", Members = ["Veli"] }, store.General);
    Check(store.Find("#g") is { Active: false }, "üye olunmayan grup etkin");
    Check(store.Export().Count == 1, "dışa aktarım");
    Check(EmojiText.IsJumbo("👨‍💻🔥") && !EmojiText.IsJumbo("a😀") && !EmojiText.IsJumbo("123"), "büyük emoji");
    Check(AttachmentCache.SafeName("C:/x/..\\a\u202Egpj.exe") is "agpj.exe", "güvenli ad");
    Check(!AttachmentCache.CanOpen("a.exe") && !AttachmentCache.CanOpen("a.lnk") && AttachmentCache.CanOpen("a.PNG"), "açılabilir türler");
    return Task.CompletedTask;
});

Console.WriteLine($"\n{passed} geçti, {failed} kaldı");
return failed == 0 ? 0 : 1;

/// <summary>Gelen paketleri kuyruğa alan test istemcisi.</summary>
sealed class Peer : IDisposable
{
    private readonly Channel<ChatPacket> _inbox = Channel.CreateUnbounded<ChatPacket>();
    private readonly TaskCompletionSource<string> _reason = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ChatClientService Client { get; } = new();

    public static string KeyFor(string name) => "key-" + name.ToUpperInvariant();

    public static async Task<Peer> Join(ChatServer server, string name)
    {
        var peer = new Peer();
        peer.Client.PacketReceived += p => peer._inbox.Writer.TryWrite(p);
        peer.Client.Disconnected += reason => peer._reason.TrySetResult(reason);
        await peer.Client.ConnectAsync("127.0.0.1", server.Port, name, key: KeyFor(name));
        return peer;
    }

    public async Task<ChatPacket> Next(Func<ChatPacket, bool> match)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (true)
        {
            ChatPacket packet = await _inbox.Reader.ReadAsync(timeout.Token);
            if (match(packet))
                return packet;
        }
    }

    public Task<string> Reason() => _reason.Task.WaitAsync(TimeSpan.FromSeconds(8));

    public void Dispose() => Client.Dispose();
}
