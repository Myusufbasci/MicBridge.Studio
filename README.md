# MicBridge Studio

MicBridge Studio, C# .NET 8 ve DevExpress WinForms altyapısı üzerinde geliştirilmiş akıllı bir ses kartı, soundboard ve ses efekti yönetim otomasyonudur. Sanal ses kablosu (Virtual Audio Cable) yönlendirmesi, 32 bağımsız slotlu soundboard matrisi, otomatik mikrofon ducking desteği, SQLite tabanlı kütüphane yönetimi ve Google Gemini API destekli akıllı ses efekti (preset) oluşturma yeteneklerini modern stüdyo arayüzünde sunar.

## Kullanılan Teknolojiler

- **Dil & Çalışma Zamanı:** C# 12, .NET 8 (`net8.0-windows`)
- **Arayüz Kütüphanesi:** DevExpress WinForms 26.1.6 (`DevExpress.Win`, `DevExpress.Win.Grid`, `DevExpress.Win.Navigation`, `DevExpress.Win.Reporting`)
- **Veritabanı & ORM:** SQLite, Entity Framework Core 8 (`Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`)
- **Ses Motoru:** NAudio 2.2.1
- **Yapay Zeka Servisi:** Google Gemini REST API (`HttpClient` ve `System.Text.Json`)
- **Birim Test:** xUnit 2.9.3 & .NET Test SDK

## Kurulum ve Çalıştırma

### 1. Yapılandırma
Uygulama ayarlarını tanımlamak için `MicBridge.UI/appsettings.example.json` dosyasını aynı dizinde `appsettings.json` adıyla çoğaltın ve geçerli Gemini API anahtarınızı girin:

```bash
copy MicBridge.UI\appsettings.example.json MicBridge.UI\appsettings.json
```

### 2. Derleme
Çözümü komut satırından derlemek için kök dizinde şu komutu çalıştırın:

```bash
dotnet build
```

### 3. Testleri Çalıştırma
Birim test paketini çalıştırmak için:

```bash
dotnet test
```

### 4. Uygulamayı Başlatma
Kullanıcı arayüzünü başlatmak için:

```bash
dotnet run --project MicBridge.UI
```
