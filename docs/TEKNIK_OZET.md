# Teknik Özet

## 1. TCP ve paket yapışması
- TCP güvenilir ve sıralı bir **bayt akışı** sağlar; "mesaj" kavramı yoktur. Bir `Write`, karşıda bir `Read` demek değildir.
- Nagle algoritması ve ağ tamponları küçük mesajları birleştirebilir, büyükleri bölebilir. `NoDelay` yalnızca gecikmeyi azaltır, **sorunu çözmez**.
- Çözüm **çerçeveleme**: `ChatPacket` → tek satır JSON → `WriteLineAsync` (`\n`). Okuyan `ReadLineAsync` ile `\n` görene kadar biriktirir.
- JSON metin içindeki satır sonunu kaçışlı (`\n` iki karakter) yazdığı için ayraç pakette hiç geçmez.
- BOM'suz UTF-8: akışın başına fazladan 3 bayt eklenmez, Türkçe karakterler bozulmaz.
- `StreamReader` sınırsız büyüyebileceği için `LineLimitStream` 64 KB sınırı koyar.

## 2. async/await işleyişi
- `await`, iş parçacığını **bloklamaz**: G/Ç bitene kadar metottan çıkılır, bitince kaldığı yerden devam edilir.
- UI iş parçacığında `await` sonrası kod yine UI iş parçacığına döner (`SynchronizationContext`).
- Ağ katmanında `ConfigureAwait(false)` kullanılır: devam kodu UI'ı beklemez.
- Sunucu: bir kabul döngüsü (`AcceptTcpClientAsync`) + istemci başına bir okuma görevi + bir gönderme görevi.
- `async void` yalnızca olay işleyicilerinde kullanılır ve içlerinde beklenen hatalar yakalanır.

## 3. UI iş parçacığı güvenliği
- WinForms kontrollerine yalnızca onları oluşturan iş parçacığı dokunabilir.
- Ağ olayları arka planda tetiklenir; formlar `OnUi(...)` yardımcı metoduyla `InvokeRequired` ise `BeginInvoke` çağırır.
- `Invoke` çağıranı UI bitene kadar bekletir (kapanışta kilitlenme riski); `BeginInvoke` kuyruğa bırakıp döner.
- Kapanmış forma erişmemek için `IsDisposed` / `IsHandleCreated` denetlenir.

## 4. Eşzamanlılık (sunucu)
- `ConcurrentDictionary` tek işlemleri güvenli yapar; "ekle + onayla + listeyi duyur" gibi **bileşik** işlemler için ayrıca `_gate` kilidi vardır.
- Kilit içinde ağ G/Ç yapılmaz; paketler istemcinin `Channel` kuyruğuna bırakılır. Yavaş istemci diğerlerini bekletmez, kuyruğu dolarsa kesilir.
- Aynı sokete eşzamanlı yazma `SemaphoreSlim` ile sıraya sokulur.
- `TryRemove(KeyValuePair)` sayesinde kick ile ani kopma aynı anda olsa da "ayrıldı" bir kez gider.

## 5. İptal ve kaynak temizliği
- Sunucunun `CancellationTokenSource`'una her oturum **bağlı** (linked) bir kaynak türetir: sunucu durunca hepsi iptal olur.
- Katılım ve bağlanma için `CancelAfter` ile zaman aşımı.
- `IOException`, `SocketException` beklenen durumlardır; yakalanır, `finally` içinde oturum `Dispose` edilir.
- Nazik kapanış: gerekçe gönder → `Shutdown(Send)` → karşı taraf kapatsın → süre dolarsa iptal.

## 6. Dosya aktarımı
- Sohbet tek bağlantıdan akarken 100 MB'lık dosya aynı hattan gönderilse arkadaki mesajlar beklerdi. Bu yüzden **ayrı TCP bağlantısı** açılır.
- İlk paket `Upload`/`Download` + oturum anahtarı; ardından 32 KB'lık `Chunk` paketleri (base64, satır sınırının altında).
- Doğrudan sokete yazıldığı için yavaş alıcıda TCP akış denetimi göndericiyi kendiliğinden yavaşlatır (**backpressure**).
- Sunucu diskte kendi ürettiği adı kullanır (dizin atlama saldırısı olmaz) ve erişim listesini denetler.

## 7. Durum yönetimi ve tikler
- İstemcide `ChatStore` paketleri konuşmalara işler; arayüzden bağımsız olduğu için test edilebilir.
- Alıcı `Receipt` gönderir; sunucu **tüm** alıcılardan onay gelince gönderene "delivered" / "read" iletir.
- Çevrimdışı kullanıcının paketleri sunucuda `Queue` içinde bekler, dönünce sırayla verilir.

## 8. Renkli emoji
- `TextRenderer` (GDI) ve `Graphics.DrawString` (GDI+) renkli yazı tiplerinin renk katmanlarını çizmez.
- `EmojiText`, DirectWrite düzenini Direct2D ile aynı `HDC`'ye `EnableColorFont` seçeneğiyle çizer.
