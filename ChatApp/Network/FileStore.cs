using System.Collections.Concurrent;
using YMH219.ChatApp.Protocol;

namespace YMH219.ChatApp.Network;

/// <summary>
/// Sunucudaki geçici dosya deposu (WhatsApp'taki medya sunucusunun karşılığı).
/// Diskteki ad her zaman sunucunun ürettiği kimliktir; istemcinin verdiği ad yol olarak kullanılmaz.
/// </summary>
internal sealed class FileStore : IDisposable
{
    internal sealed class StoredFile(Attachment info, string path, string owner)
    {
        public Attachment Info { get; } = info;
        public string Path { get; } = path;

        /// <summary>Dosyayı indirebilecek kullanıcılar; "*" herkes (genel oda).</summary>
        private readonly HashSet<string> _allowed = new(StringComparer.OrdinalIgnoreCase) { owner };

        public void Grant(IEnumerable<string> users)
        {
            lock (_allowed)
                _allowed.UnionWith(users);
        }

        public bool CanRead(string user)
        {
            lock (_allowed)
                return _allowed.Contains(user) || _allowed.Contains("*");
        }
    }

    private readonly string _folder = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(), "YMH219Chat", "server", Guid.NewGuid().ToString("N"));
    private readonly ConcurrentDictionary<string, StoredFile> _files = new();
    private long _reserved;

    public bool TryReserve(long size)
    {
        if (size <= 0 || size > ProtocolRules.MaxFileBytes)
            return false;
        if (Interlocked.Add(ref _reserved, size) <= ProtocolRules.MaxStoredBytes)
            return true;
        Release(size);
        return false;
    }

    public void Release(long size) => Interlocked.Add(ref _reserved, -size);

    public (string Id, string Path) NewSlot()
    {
        Directory.CreateDirectory(_folder);
        string id = Guid.NewGuid().ToString("N");
        return (id, System.IO.Path.Combine(_folder, id));
    }

    public void Commit(Attachment info, string path, string owner) => _files[info.Id] = new StoredFile(info, path, owner);

    public StoredFile? Find(string? id) => id is not null && _files.TryGetValue(id, out StoredFile? file) ? file : null;

    public void Dispose()
    {
        _files.Clear();
        try
        {
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Süren bir aktarım dosyayı tutuyor olabilir; geçici klasör Windows tarafından temizlenir.
        }
    }
}
