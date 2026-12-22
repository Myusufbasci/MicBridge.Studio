# MicBridge Studio

**Akıllı Ses Kartı, Soundboard ve Ses Kütüphanesi Yönetim Sistemi** (C# .NET 8 & DevExpress WinForms `26.1.6`)

> **Fırat Üniversitesi Teknoloji Fakültesi — Yazılım Mühendisliği Bölümü**  
> **YMH219 — Nesne Tabanlı Programlama (2. Sınıf) Dönem Projesi**  
> **Geliştirici:** Muhammet Yusuf Başçı (`235541023`) · **Proje Yürütücüleri:** Dr. Öğr. Üyesi V. Cem BAYDOĞAN, Arş. Gör. Beyzanur DURMUŞ  
> **Final Raporu:** [`docs/MicBridge_Studio_Final_Raporu.pdf`](./docs/MicBridge_Studio_Final_Raporu.pdf) · [`docs/MicBridge_Studio_Final_Raporu.docx`](./docs/MicBridge_Studio_Final_Raporu.docx) · [`docs/Rapor.md`](./docs/Rapor.md)

---

## Temel Özellikler

- **Arşiv Bölünmüş Çalışma Alanı (`SplitContainerControl`):** Sol dar ikon menüsü (orijinal yeşil MicBridge logosu), üstte kompakt canlı kontrol şeridi ve ortada yan yana **2×6 yatay pad'li Soundboard** ile tam **Ses Kütüphanesi**; tek tıkla açılır **Canlı Mikser** paneli.
- **12 Slotlu (`2×6`, `F1`–`F12`) Canlı Soundboard:** DevExpress `GridControl` + HTML/CSS şablonlu `TileView` üzerinde çalan pad'de **11 çubuklu canlı ses dalgası animasyonu** ve ilerleme çubuğu, `ESC` ile acil durdurma, seçili olmayan kategorileri soluklaştırıp kilitleyen kategori filtreleri, ses çaldırmadan düzenleme sağlayan **Düzenleme Modu**, sürükle-bırak atama ve ilk 3 slot için Mobil Favori simgeleri (`▲ F1`, `■ F2`, `★ F3`).
- **Gerçek Zamanlı NAudio Mikser & DSP Zinciri:** 48 kHz stereo float `MixingSampleProvider` (`WdlResamplingSampleProvider`), **VB-Audio Virtual Cable / VoiceMeeter** yönlendirmesi, bypass edilebilir **Mikrofon DSP (Noise Gate + 3-bant BiQuad EQ)**, her zaman aktif **Mic Gain + Smooth Ducking + Soft Limiter**, 24 segmentli LED VU metreler ve **Mikrofon Aç / Kapa Bildirim Sesi** ataması.
- **Yapay Zeka Ses Stüdyosu (2 Ana Araç):** `gemini-4-helium` (`LOW`) + `gemini-3.8-flash-tts` (otomatik yedek model zincirli):
  1. **Toplu Otomatik Etiketleme:** Onay kutulu çoklu seçimle tek seferde birden fazla sese kategori ve etiket önerme, satır içi düzenleme ve istenmeyen etiket/satırları silme.
  2. **Yapay Zeka Ses Üretici (TTS):** Metin + ses karakteri (`Puck`, `Kore`, `Charon`, `Fenrir`, `Aoede`) ile 2–3 saniyede gerçek `.wav` seslendirme üretip ön dinleme, Kütüphane'ye kaydetme ve doğrudan Soundboard slotuna atama.
- **Sistem Tepsisi & Global Overlay (`Ctrl+Alt+M`):** Sağ alt Windows sistem tepsisi (`NotifyIcon`) ve herhangi bir uygulamanın üzerinde açılan `Ctrl+Alt+M` kısayolu.
- **20 Dil, Çift Tema & 6 Hazır Vurgu Rengi:** Arapça RTL dahil 20 dil anlık geçiş, Obsidian Koyu / Yumuşak Krem / Sistem temaları ve WCAG ≥ 4.5:1 kontrast korumalı 6 vurgu rengi.
- **Otomatik İlk Kurulum & Test Kapsamı:** İlk açılışta `DbInitializer` + `SampleAudioGenerator` ile 4 kategori, 9 WAV efekt, 12 slot, 4 ses profili ve 6 aktivite kaydı oluşturulur; 44 adet otomatik xUnit testi (`CoreSmokeTests`, `DataAccessTests`, `BusinessTests`, `LocalizationTests`) bulunur.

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
