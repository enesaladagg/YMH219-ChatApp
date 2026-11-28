# 💬 YMH219 Chat

> **YMH 219 – Nesne Tabanlı Programlama** dersi için C# / .NET 8 Windows Forms ile geliştirilmiş,
> satır çerçeveli JSON protokolü kullanan, çok istemcili TCP istemci-sunucu sohbet sistemi.

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4) ![WinForms](https://img.shields.io/badge/UI-Windows%20Forms-0078D4) ![TCP](https://img.shields.io/badge/ağ-TCP%2FIP-2ea44f)

**Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128

---

## 🛠 Kullanılan Teknolojiler / NuGet Paketleri
- C# 12, .NET 8, Windows Forms (`net8.0-windows10.0.19041.0`)
- `System.Net.Sockets` (`TcpListener`, `TcpClient`), `async/await`, `CancellationTokenSource`
- `System.Text.Json`, `System.Threading.Channels`, `ConcurrentDictionary`
- Windows `MediaCapture` (kamera ile görüntülü mesaj)

| NuGet paketi | Sürüm | Ne için? |
|---|---|---|
| `Vortice.Direct2D1` | 3.6.2 | DirectWrite ile **renkli** emoji çizimi (GDI+ emojileri tek renk çizer) |
| `NAudio` | 2.2.1 | Sesli mesaj kaydı ve oynatma |

Balonlar, avatarlar, sticker'lar ve butonlar kodla çizilir; hazır UI kütüphanesi veya görsel dosyası yoktur.

## 🚀 Kurulum ve Çalıştırma
**Gereksinimler:** Windows 10 (1809+) / 11, .NET 8 SDK (veya üstü SDK + .NET 8 Desktop Runtime),
Visual Studio 2022 (*.NET masaüstü geliştirme*). İlk derlemede NuGet paketleri için internet gerekir.

**Visual Studio:** `YMH219-ChatApp.sln` → başlangıç projesi **ChatApp** → `F5`.

**Komut satırı:**
```powershell
dotnet run --project ChatApp
```

| Düğme | Sonuç | Komut satırı karşılığı |
|---|---|---|
| ⚡ Hızlı Test | 1 sunucu + 2 bağlı istemci (Enes, Ayşe) | `dotnet run --project ChatApp -- --demo` |
| 🖥 Sunucu Aç | Sunucu paneli | `-- --server` |
| 👤 İstemci Aç | Yeni bir kişi (istediğiniz kadar açılabilir) | `-- --client` |

**Testler:**
```powershell
dotnet run --project tests/ChatApp.Tests
```

### Yerel ağda iki bilgisayarla
1. 1. bilgisayarda **Sunucu Aç** → "Yerel ağa aç" işaretli → **Başlat**. Durum satırında yerel IP görünür.
2. Windows Güvenlik Duvarı sorarsa **Özel ağlar** için izin verin.
3. 2. bilgisayarda **İstemci Aç** → sunucu adresine bu IP'yi yazın → **Bağlan**.

## ✨ Temel Özellikler
- Kullanıcı adıyla bağlanma; **Bağlan**, **Mesaj Gönder** (➤ / Enter), **Bağlantıyı Kes**; zaman damgalı mesajlar
- **Sohbetler:** Genel Oda, birebir sohbet, **gruplar** (kurma, yöneticinin üye eklemesi, ayrılma)
- Son mesaj önizlemesi, okunmamış rozeti, çevrimiçi / son görülme, "yazıyor…", "Hakkımda"
- **Tikler:** ✓ gönderildi, ✓✓ iletildi, mavi ✓✓ okundu; çevrimdışı kişiye mesaj dönünce teslim edilir
- **Mesaj işlemleri** (sağ tık): tepki, yanıtla, ilet, kopyala, düzenle, herkesten sil
- **Renkli emoji** seçici (klavyeden `Windows + .` de çalışır) ve uygulamaya özgü **12 sticker**; kendi görselinden sticker
- **Medya:** fotoğraf, video, her tür dosya (en çok 100 MB), **sesli mesaj**, **görüntülü mesaj**; `Ctrl+V` ve sürükle-bırak
- Sohbet listesinde ve sohbet içinde arama
- **Görünüm penceresi** (palet düğmesi): açık (varsayılan) / koyu tema, **8 renk paleti**, **7 hazır arka plan** veya **kendi resmin** (yumuşatma ayarlı); seçim hatırlanır
- **Sunucu paneli:** kullanıcı, IP:port, bağlantı zamanı, mesaj sayısı; **Kick** ve sistem duyurusu
- Sohbet / sunucu günlüğünü `.txt` veya `.json` olarak dışa aktarma
- `/w kullanıcı mesaj` ile doğrudan özel sohbete geçiş

## 🖼 Ekran Görüntüleri
| Grup sohbeti (açık tema, varsayılan) | Koyu tema, birebir sohbet |
|---|---|
| ![Grup sohbeti](docs/screenshots/istemci.png) | ![Koyu tema](docs/screenshots/koyu-tema.png) |

| Görünüm ayarları | Giriş |
|---|---|
| ![Görünüm](docs/screenshots/gorunum.png) | ![Giriş](docs/screenshots/giris.png) |

| Başlangıç seçici |
|---|
| ![Başlangıç](docs/screenshots/baslangic.png) |

| Sticker paketi | Sunucu paneli |
|---|---|
| ![Sticker](docs/screenshots/sticker.png) | ![Sunucu](docs/screenshots/sunucu.png) |

## 🎨 WhatsApp Analizi: Ne Alındı, Ne Farklı?
| WhatsApp | Bu projede |
|---|---|
| Solda sohbet listesi, sağda konuşma | Aynı düzen |
| Tik sistemi, yanıt, tepki, herkesten silme | Aynı davranışlar |
| Yazı kutusu boşken mikrofon düğmesi | Aynı |
| Yeşil kimlik, duvar kâğıdı seçimi | Seçilebilir renk paleti; kodla çizilen "Kod", "Aurora" gibi arka planlar veya kendi resmin |
| Hazır sticker paketleri | **Yazılımcı temalı**, kodla çizilen sticker'lar ("Derlendi!", "Bug var!", "Deadline!") |
| — | Herkese açık **Genel Oda**, `/w` komutu, sunucu yönetim paneli |

**Kapsam dışı:** canlı sesli/görüntülü arama, durum (hikâye), kanallar, uçtan uca şifreleme, telefon numarasıyla hesap.

## 📡 Protokol
TCP bir **bayt akışıdır**; mesaj sınırı yoktur. Çözüm: her paket **tek satır UTF-8 JSON + `\n`**.

```json
{"type":"Private","sender":"Ali","target":"Veli","content":"selam","kind":"Text","id":"…","timestamp":"2026-11-27T15:45:00+03:00"}
```

| `type` | Görevi |
|---|---|
| `Join`, `Leave` | Katılım / onay; ayrılış veya sunucunun kapatma gerekçesi |
| `Broadcast`, `Private`, `Group` | Mesaj (`kind`: Text, Sticker, Image, Voice, Video, File) |
| `System`, `UserList` | Bildirim; kişi listesi |
| `GroupCreate`, `GroupAdd`, `GroupLeave`, `GroupInfo` | Grup yönetimi |
| `Typing`, `Receipt`, `Reaction`, `Edit`, `Delete`, `Profile` | Etkileşimler |
| `Upload`, `Download`, `Chunk`, `Done` | Dosya aktarımı |

**Dosyalar ayrı bir TCP bağlantısından**, 32 KB'lık base64 parçalarla gider; büyük dosya sohbeti bekletmez.
Aktarım bağlantısı, sohbet oturumuna verilen gizli anahtarla yetkilendirilir.

**Güvenlik kuralları:** gönderen, zaman, mesaj kimliği ve dosya bilgisi sunucuda yazılır; dosyayı yalnızca
mesajın alıcıları indirebilir; yalnızca sahibi düzenleyip silebilir; dosya adları temizlenir; çalıştırılabilir
dosyalar uygulamadan açılmaz ve indirilenler "internetten geldi" olarak işaretlenir.

## 🏛 Mimari
```
ChatApp/
├── Protocol/   ChatPacket, ProtocolRules, ChatCommand
├── Network/    ChatServer (+ .Messaging, .Files), ClientSession, ChatClientService,
│               PacketConnection, LineLimitStream, FileStore, FileTransfer
├── Models/     Conversation, ChatMessage, ChatStore
├── Services/   AudioService, CameraRecorder, AttachmentCache, IdentityStore, AppearanceStore,
│               StickerPack, EmojiCatalog, HistoryExporter, NetworkInfo
├── Rendering/  EmojiText (DirectWrite)
├── Controls/   ChatView, ConversationList, PickerPanel, ModernButton, RoundedPanel, ThemedMenu
├── Forms/      LauncherForm, ServerForm, ClientForm (+ .Compose, .Media, Designer), Dialogs, CameraForm, AppearanceForm
└── Theming/    Theme, Wallpaper, Icons
tests/ChatApp.Tests/   → 20 test (gerçek soketlerle uçtan uca)
```
Bağımlılık yönü: `Forms → Models / Network → Protocol`. Ağ katmanı hiçbir arayüz sınıfını tanımaz.

| OOP ilkesi | Nerede? |
|---|---|
| Kapsülleme | `ChatServer` sözlüklerini dışarı açmaz; arayüz değişmez `ClientInfo` alır |
| Tek sorumluluk | Çerçeveleme `PacketConnection`, durum `ChatStore`, çizim `ChatView`, depolama `FileStore` |
| Kompozisyon | İstemci, sunucu ve dosya aktarımı aynı `PacketConnection` sınıfını kullanır |
| Kalıtım / override | Özel kontroller `Control`, `Button`, `ListBox`, `Panel`'den türer |
| Olaya dayalı tasarım | `PacketReceived`, `Disconnected`, `Logged`, `ClientsChanged`, `MediaClicked` |

`ClientHandler` (istemci başına işleyici) rolünü `ClientSession` sınıfı üstlenir.
Teknik anlatım: [docs/TEKNIK_OZET.md](docs/TEKNIK_OZET.md)

## 🧪 Test Senaryoları
| # | Adım | Beklenen |
|---|---|---|
| 1 | Hızlı Test → Genel Oda'ya yaz | İki istemcide de saatli balon; sunucuda sayaç artar |
| 2 | Ayşe'ye özel yaz, Ayşe sohbeti açsın | ✓ → mavi ✓✓ |
| 3 | 👥 Yeni grup → üyeleri seç → mesaj at | Yalnız üyeler görür |
| 4 | ☺ → emoji ve sticker gönder; `Windows + .` ile emoji yaz | Balonlarda renkli görünür |
| 5 | 📎 ile fotoğraf ve belge gönder | Fotoğraf önizlemeli, belge tıklayınca iner |
| 6 | Kutu boşken 🎤 → konuş → Gönder; alıcı ▶ | Ses çalar |
| 7 | 📹 → kaydet → gönder | Video mesajı; tıklayınca oynar |
| 8 | Sağ tık: tepki, yanıtla, düzenle, sil | Her iki tarafta güncellenir |
| 9 | "enes" adıyla ikinci istemci | "ad kullanımda" |
| 10 | İstemci penceresini kapat; Kick; sunucuyu durdur | `[Sistem] … ayrıldı`; gerekçe gösterilir, çökme yok |
| 11 | Dışa aktar → `.txt` ve `.json` | Zaman damgalı dosya |

## ⚠ Bilinen Sınırlamalar / Geliştirme Notları
- **Şifreleme ve parola yoktur.** Trafik düz metindir; güvenilmeyen ağlarda kullanılmamalıdır (ileride `SslStream`).
- Cihaz anahtarı parola değildir; ağı dinleyen biri görebilir.
- Gruplar, hesaplar, bekleyen mesajlar ve dosyalar **sunucu kapanınca silinir**; istemci geçmişi pencere kapanınca silinir.
- Aynı bilgisayardaki pencereler cihaz anahtarını paylaşır.
- Hız sınırlama (flood koruması) ve eşzamanlı bağlantı üst sınırı yoktur.
- Yazı kutusunda emojiler tek renk görünür; gönderilen balonda renklidir. Windows ülke bayrağı emojilerini harf olarak çizer.
- Balon içindeki metin seçilemez; sağ tıkla kopyalanır. Sohbet görünümü son 500 mesajı gösterir.
- Videolar uygulama içinde değil, varsayılan oynatıcıda açılır.
- Yalnızca IPv4 dinlenir.

---
**Ders:** YMH 219 – Nesne Tabanlı Programlama  ·  **Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128
