# 6 Adımlı Git Commit Planı

Komutlar proje kökünde, sırayla çalıştırılır.

> Not: Giriş noktası (`Program.cs`) 5. adımda, test projesi 6. adımda eklendiği için ara commit'ler
> tek başına derlenmez; çözüm 6. adımın sonunda tam olarak derlenir.

## 1) İskelet
```powershell
git init -b main
git add .gitignore YMH219-ChatApp.sln ChatApp/ChatApp.csproj
git commit -m "chore: .NET 8 WinForms çözüm iskeleti, paketler ve .gitignore"
```

## 2) Protokol ve modeller
```powershell
git add ChatApp/Protocol ChatApp/Models
git commit -m "feat(protocol): satır çerçeveli JSON paketleri ve sohbet modelleri"
```

## 3) Ağ katmanı
```powershell
git add ChatApp/Network
git commit -m "feat(network): sunucu, gruplar, tikler ve ayrı bağlantıdan dosya aktarımı"
```

## 4) Servisler, çizim ve kontroller
```powershell
git add ChatApp/Services ChatApp/Rendering ChatApp/Theming ChatApp/Controls
git commit -m "feat(ui): renkli emoji, sticker, ses/kamera servisleri ve özel kontroller"
```

## 5) Formlar
```powershell
git add ChatApp/Forms ChatApp/Program.cs ChatApp/ChatAppContext.cs
git commit -m "feat(forms): başlangıç seçici, sunucu paneli ve sohbet penceresi"
```

## 6) Testler ve belgeler
```powershell
git add tests docs README.md
git commit -m "test: uçtan uca testler; docs: README, teknik özet ve ekran görüntüleri"
```

## GitHub'a gönderme
```powershell
git remote add origin https://github.com/enesaladagg/YMH219-ChatApp.git
git push -u origin main
```
