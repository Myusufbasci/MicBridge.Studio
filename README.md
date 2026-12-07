# MicBridge Studio

**C# (.NET 8) & DevExpress 26.1.6 tabanlı Akıllı Ses Kartı, 12 Slotlu Stream Deck Soundboard ve Google Gemini AI Ses Efekti Yönetim Sistemi**

> **2. Sınıf Nesne Tabanlı Programlama (OOP) Dönem Projesi** — N-Katmanlı mimari, SQLite + Entity Framework Core Code-First, NAudio gerçek zamanlı 48 kHz DSP/mikser motoru, DevExpress WinForms `WXI` çift tema arayüzü ve Google Gemini REST API entegrasyonu.

---

## Temel Özellikler

- **12 Slotlu (`4×3`, `F1`–`F12`) Stream Deck Soundboard:** DevExpress `GridControl` + HTML/CSS şablonlu `TileView` üzerinde kategori filtreli pad kartları, `ESC` ile anında tümünü durdurma, slot bazlı ses seviyesi / `Loop` / `Ducking` kontrolü, kütüphaneden doğrudan sürükle-bırak (Drag & Drop) atama ve ilk 3 slot için Android eşlikçi uygulamayla ortak **Mobil Favori** simgeleri (`▲ F1`, `■ F2`, `★ F3`).
- **Gerçek Zamanlı NAudio Mikser & DSP Zinciri:** 48 kHz stereo float `MixingSampleProvider` (otomatik `WdlResamplingSampleProvider` normalizasyonu), fiziksel hoparlör veya **VB-Audio Virtual Cable / VoiceMeeter** sanal ses kablosu yönlendirmesi; bypass edilebilir **Noise Gate + 3-bant BiQuad EQ (120 Hz / 1 kHz / 6 kHz)**; her zaman aktif **Mic Gain + Smooth Ducking + Soft Limiter**; çift tamponlu 24 segmentli LED VU metreler.
- **Mikrofon Aç / Kapa Sesi (Unmute / Mute Cue):** Mikrofon açıldığında veya susturulduğunda kütüphaneden seçilen bildirim sesinin otomatik çalınması (`studio-settings.json` içinde kalıcı saklama).
- **Göz Dostu Çift Tema & 6 Hazır Vurgu Rengi:** DevExpress `WXI` skininin 45 `SvgPalette` renk token'ı programatik olarak eşlenerek sıfır parlak beyazlı **Yumuşak Krem (`#DFD9CE` / `#EAE5DC`)**, yüksek kontrastlı **Obsidian Koyu (`#09090B` / `#111114`)** ve Windows temasını izleyen **Sistem** modları; 6 hazır vurgu rengi (**Yeşil**, **Mavi**, **Turkuaz**, **Mor**, **Turuncu**, **Kırmızı**) + WCAG ≥ 4.5:1 kontrast korumalı özel renk seçici (`Ayarlar` sekmesi).
- **Google Gemini AI Ses Stüdyosu (3 Senaryo + Çevrimdışı Demo):** `gemini-4-hydrogen` (`thinkingLevel: "LOW"`) modeliyle:
  1. Doğal dilden **DSP Ses Preseti Üretimi** (6 parametreli JSON şeması → veritabanı + canlı motor)
  2. Doğal dille kütüphanede **Anlamsal Ses Arama (Semantic Search)**
  3. Dosya adı/başlıktan **Otomatik Kategori ve Etiket Önerisi**
  4. API anahtarı yapılandırılmadığında kesintisiz **Çevrimdışı Demo Önizleme** yedeği.
- **Ses Kütüphanesi & DevExpress `XtraReport` PDF Raporlama:** `GridControl` üzerinde canlı `FindPanel` araması, kategori gruplama, satır içi ön dinleme, Excel/PDF dışa aktarımı ve A4 formatında programatik `StudioUsageReport` (`XtraReport`) PDF/baskı raporu.
- **Otomatik İlk Kurulum & Test Kapsamı:** İlk açılışta `DbInitializer` + `SampleAudioGenerator` ile 4 kategori, 9 gerçek WAV efekt dosyası, 12 slot, 4 ses preseti ve 6 aktivite kaydı otomatik oluşturulur; 21/21 xUnit birim ve entegrasyon testi geçer.

---

## Ekran Görüntüleri

### Obsidian Koyu Soundboard & Canlı Mikser
![Obsidian Koyu Soundboard ve Canlı Mikser](./docs/screenshots/01_dark_soundboard.png)

### Göz Dostu Mat Yumuşak Krem Tema & Mavi Vurgu Rengi
| Yumuşak Krem (Varsayılan Yeşil Vurgu) | Yumuşak Krem (Mavi `#2563EB` Vurgu) |
|---|---|
| ![Yumuşak Krem Soundboard](./docs/screenshots/02_cream_soundboard.png) | ![Yumuşak Krem Mavi Vurgu](./docs/screenshots/03_cream_soundboard_blue.png) |

### Ses Kütüphanesi (`GridControl`) & Google Gemini AI Ses Stüdyosu
| Ses Kütüphanesi (`GridControl`) | Google Gemini AI (Yumuşak Krem) | Google Gemini AI (Obsidian Koyu) |
|---|---|---|
| ![Ses Kütüphanesi](./docs/screenshots/04_cream_library.png) | ![Gemini AI Yumuşak Krem](./docs/screenshots/05_cream_ai.png) | ![Gemini AI Obsidian Koyu](./docs/screenshots/06_dark_ai.png) |

---

## Katmanlı Mimari (N-Tier)

```text
MicBridge.Studio/
├── MicBridge.Studio.sln
├── NuGet.Config                  # Paket kaynakları ve yerel DevExpress önbelleği
├── MicBridge.Core/               # (net8.0) Entities (BaseEntity), Interfaces (10), DTOs, Enums, Exceptions (6), StudioPaletteTokens
├── MicBridge.DataAccess/         # (net8.0) AppDbContext (EF Core SQLite), Generic Repository<T>, UnitOfWork, DbInitializer, SampleAudioGenerator
├── MicBridge.Business/           # (net8.0-windows) BaseService<T>, 5 İş Servisi, NAudioEngineService, StudioDspSampleProvider, GeminiAiService
├── MicBridge.UI/                 # (net8.0-windows) DevExpress 26.1.6 RibbonForm, DockPanels, TileView, GridControl, SettingsPanelControl, XtraReport
├── MicBridge.Tests/              # (net8.0-windows) xUnit 2.9.3 — 21/21 Birim & Entegrasyon Testi
└── docs/                         # Dönem Projesi Raporu, ER & UML Diyagramları, OOP Referansları ve Ekran Görüntüleri
```

---

## Kullanılan Teknolojiler

| Teknoloji / Paket | Sürüm | Rol |
|---|---:|---|
| **.NET / C#** (`net8.0`, `net8.0-windows`) | 8.0 | Çekirdek iş mantığı ve Windows Forms masaüstü barındırma |
| **DevExpress WinForms** (`DevExpress.Win`, `Charts`, `Reporting`, `Images`) | 26.1.6 | `RibbonControl`, `GridControl`, HTML/CSS `TileView`, `DockManager`, `NavigationFrame`, `XtraReport`, `AlertControl`, `OverlayForm`, özel `WXI` `SvgPalette` |
| **Entity Framework Core + SQLite** (`Microsoft.EntityFrameworkCore.Sqlite`, `.Design`) | 8.0.33 | Code-First ilişkisel veritabanı (5 tablo, `Restrict`/`SetNull` bütünlüğü) |
| **NAudio** | 2.2.1 | WASAPI / `WaveOutEvent` çıkışı, 48 kHz `MixingSampleProvider`, `BiQuadFilter` DSP |
| **Google Gemini REST API** (`HttpClient`) | `gemini-4-hydrogen` (`LOW`) | DSP preset üretimi, anlamsal ses arama, otomatik etiket/kategori önerisi |
| **Microsoft.Extensions.DependencyInjection / Configuration.Json** | 8.0.1 | Constructor DI ve katmanlı JSON/ortam değişkeni yapılandırması |
| **xUnit** (`xunit`, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`) | `2.9.3` / `17.11.1` / `2.8.2` | Otomatik birim ve entegrasyon testleri (21/21) |

---

## Kurulum ve Çalıştırma

### Ön Koşullar
- Windows 10 veya Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- DevExpress WinForms `26.1.6` NuGet paketleri (yerel DevExpress önbelleği veya DevExpress NuGet feed'i)
- *(Opsiyonel — sanal mikrofon yönlendirme için)* [VB-Audio Virtual Cable](https://vb-audio.com/Cable/)

### Derleme, Çalıştırma ve Test Komutları

`MicBridge.Studio` dizini içinde aşağıdaki komutları çalıştırın:

```powershell
# 1. NuGet paketlerini geri yükle
dotnet restore MicBridge.Studio.sln

# 2. Çözümü derle
dotnet build MicBridge.Studio.sln -c Release

# 3. 21 birim ve entegrasyon testini çalıştır
dotnet test MicBridge.Studio.sln -c Release

# 4. Masaüstü uygulamasını başlat
dotnet run --project MicBridge.UI/MicBridge.UI.csproj -c Release
```

İlk çalıştırmada SQLite veritabanı (`micbridge.db`), örnek WAV ses dosyaları (`Samples/`) ve kullanıcı görünüm tercihleri (`studio-settings.json`) otomatik olarak `%LOCALAPPDATA%\MicBridgeStudio\` klasöründe oluşturulur.

---

## Google Gemini API Anahtarı Kurulumu (Güvenlik)

> **Güvenlik Kuralı:** Google Gemini API anahtarı hiçbir zaman kaynak koda veya repodaki `appsettings.json` dosyasına yazılmaz. `appsettings.local.json`, `*.db` ve `*.env` dosyaları `.gitignore` ile korunmaktadır.

Canlı Gemini AI özelliklerini etkinleştirmek için aşağıdaki **iki güvenli yöntemden birini** seçin (yapılandırmasanız bile uygulama **Çevrimdışı Demo Önizleme** moduyla eksiksiz çalışır):

### Yöntem 1 — Ortam Değişkeni (Önerilen)
```powershell
$env:GEMINI_API_KEY = "AIza...SIZIN_ANAHTARINIZ..."
dotnet run --project MicBridge.UI/MicBridge.UI.csproj
```

### Yöntem 2 — Yerel Yapılandırma Dosyası (`appsettings.local.json`)
`%LOCALAPPDATA%\MicBridgeStudio\appsettings.local.json` (veya çalışma dizininde git-ignored `appsettings.local.json`) dosyasını oluşturun:

```json
{
  "Gemini": {
    "ApiKey": "AIza...SIZIN_ANAHTARINIZ...",
    "Model": "gemini-4-hydrogen",
    "ThinkingLevel": "LOW"
  }
}
```

---

## Dokümantasyon

Projenin dönem raporu ve teknik tasarım belgeleri `docs/` klasöründe yer almaktadır:

- **[Yazılı Dönem Projesi Raporu (`docs/Rapor.md`)](./docs/Rapor.md)** — Kapak, özet, teknoloji yığını, ER/UML şemaları, ekran görüntüleri, karşılaşılan zorluklar ve akademik dürüstlük beyanı.
- **[Veritabanı ve ER Diyagramı (`docs/ER-Diyagrami.md`)](./docs/ER-Diyagrami.md)** — 5 tablo, kısıtlar, `DeleteBehavior` kuralları ve tohum verisi ayrıntıları.
- **[UML Sınıf Diyagramı (`docs/UML-Sinif-Diyagrami.md`)](./docs/UML-Sinif-Diyagrami.md)** — Katmanlı mimari ve sınıf ilişkileri.
- **[OOP İlkeleri ve Kod Referansları (`docs/OOP-Kavramlari.md`)](./docs/OOP-Kavramlari.md)** — Kalıtım, kapsülleme, çok biçimlilik, arayüzler, generics ve özel istisnaların kod karşılıkları.
