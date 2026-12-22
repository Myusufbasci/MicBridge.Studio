# MicBridge Studio — Nesne Tabanlı Programlama Dönem Projesi Raporu

<div align="center">

---

### **Fırat Üniversitesi / Teknoloji Fakültesi / Yazılım Mühendisliği Bölümü**
### **YMH219 — Nesne Tabanlı Programlama (2. Sınıf) — Dönem Projesi**

# **MicBridge Studio**
### *Akıllı Ses Kartı, Soundboard ve Ses Kütüphanesi Yönetim Sistemi*

---

| Bilgi Alanı | Değer |
|---|---|
| **Proje Adı** | Akıllı Ses Kartı, Soundboard ve Ses Kütüphanesi Yönetim Sistemi (`MicBridge Studio`) |
| **Ders** | YMH219 — Nesne Tabanlı Programlama (2. Sınıf) |
| **Proje Yürütücüleri** | Dr. Öğr. Üyesi V. Cem BAYDOĞAN · Arş. Gör. Beyzanur DURMUŞ |
| **Dönem** | 2026–2027 Güz Dönemi |
| **Proje Türü** | Bireysel Dönem Projesi |
| **Geliştirici** | Muhammet Yusuf Başçı |
| **Öğrenci Numarası** | 235541023 |
| **Üniversite / Fakülte / Bölüm** | Fırat Üniversitesi / Teknoloji Fakültesi / Yazılım Mühendisliği Bölümü |
| **Teslim Tarihi** | Aralık 2026 |
| **Resmî Rapor (Word / PDF)** | `docs/MicBridge_Studio_Final_Raporu.docx` · `docs/MicBridge_Studio_Final_Raporu.pdf` |
| **GitHub Deposu** | [https://github.com/Myusufbasci/MicBridge.Studio](https://github.com/Myusufbasci/MicBridge.Studio) |

---

</div>

## İçindekiler

1. [Özet ve Projenin Amacı](#1-özet-ve-projenin-amacı)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Veritabanı Tasarımı (Tablolar, İlişkiler ve ER Şeması)](#3-veritabanı-tasarımı-tablolar-ilişkiler-ve-er-şeması)
4. [Sınıf Yapısı, Katmanlı Mimari ve OOP İlkeleri](#4-sınıf-yapısı-katmanlı-mimari-ve-oop-ilkeleri)
5. [Ekran Görüntüleri ile Uygulamanın Tanıtımı](#5-ekran-görüntüleri-ile-uygulamanın-tanıtımı)
6. [Karşılaşılan Zorluklar ve Çözümleri](#6-karşılaşılan-zorluklar-ve-çözümleri)
7. [Sonuç, Akademik Dürüstlük Beyanı ve Kaynaklar](#7-sonuç-akademik-dürüstlük-beyanı-ve-kaynaklar)

---

## 1. Özet ve Projenin Amacı

### 1.1. Problemin Tanımı ve Alan Seçimi

Nesne Tabanlı Programlama (OOP) derslerinde sıkça tercih edilen klasik stok, kütüphane veya otel otomasyonları temel CRUD (Oluşturma, Okuma, Güncelleme, Silme) işlemlerini gösterebilse de gerçek zamanlı donanım etkileşimi, çoklu iş parçacığı (multithreading) senkronizasyonu, sinyal işleme ve modern masaüstü tasarım disiplini açısından sınırlı kalmaktadır. Günümüzde çevrimiçi toplantılar, ders sunumları, podcast kayıtları ve canlı yayınlar yapan kullanıcılar; mikrofon seslerini gerçek zamanlı olarak düzenlemek, tek tuşla ses efektleri (soundboard) tetiklemek ve bu karışımı sanal bir mikrofon üzerinden Discord, Zoom, OBS Studio veya Microsoft Teams gibi uygulamalara iletmek için birden fazla dağınık yazılım kullanmak zorunda kalmaktadır.

**MicBridge Studio**, bu ihtiyacı tek bir modern Windows masaüstü uygulamasında birleştiren **akıllı bir ses kartı, 12 slotlu Stream Deck tarzı soundboard ve yapay zeka destekli ses efekti yönetim sistemidir**. Proje, 2. Sınıf Nesne Tabanlı Programlama dönem projesi yönergesinin tüm mimari, veritabanı, arayüz (DevExpress) ve yapay zeka gereksinimlerini eksiksiz karşılayacak biçimde C# ve .NET 8 üzerinde 5 katmanlı (N-Tier) mimariyle geliştirilmiştir.

### 1.2. Temel Amaçlar ve Özellik Özeti

Uygulamanın temel hedefleri ve sunduğu yetenekler şunlardır:

- **12 Slotlu (`4×3`, `F1`–`F12`) Stream Deck Tarzı Soundboard:** DevExpress `GridControl` + HTML/CSS şablonlu `TileView` üzerinde 12 geniş pad kartı; tek tıkla veya `F1`–`F12` kısayollarıyla anında tetikleme, `ESC` ile acil durdurma, kategoriye göre filtreleme, sürükle-bırak (Drag & Drop) ile kütüphaneden doğrudan slot atama, slot bazlı ses seviyesi, döngü (`Loop`) ve otomatik ses kısma (`Ducking`) desteği.
- **Canlı Mikser, DSP Zinciri ve Sanal Ses Kablosu Yönlendirme:** NAudio 2.2.1 tabanlı 48 kHz stereo float mikser hattı; fiziksel hoparlör veya **VB-Audio Virtual Cable / VoiceMeeter** gibi sanal ses kablolarına gerçek zamanlı yönlendirme; bypass edilebilir **Noise Gate + 3-bant BiQuad EQ (120 Hz, 1 kHz, 6 kHz)** ve her zaman aktif **Mic Gain + Smooth Ducking + Soft Limiter** DSP zinciri; 24 segmentli çift tamponlu donanım tarzı LED VU metreler.
- **Mikrofon Aç/Kapa Bildirim Sesi (Unmute / Mute Cue):** Kullanıcı mikrofonunu açtığında veya susturduğunda seçili kısa bir uyarı sesinin (ör. telsiz anlaşıldı veya çan sesi) otomatik çalınabilmesi ve bu tercihin yerel ayar dosyasında kalıcı tutulması.
- **Tam CRUD Ses Kütüphanesi ve PDF/Excel Raporlama:** SQLite + Entity Framework Core Code-First üzerinde ses parçalarının ve kategorilerin yönetimi, satır içi anlık ön dinleme, canlı `FindPanel` araması, Excel/PDF dışa aktarım ve DevExpress `XtraReport` (`StudioUsageReport`) ile A4 formatında stüdyo özet raporu oluşturma.
- **Google Gemini Yapay Zeka Ses Stüdyosu:** `HttpClient` üzerinden doğrudan Google Gemini REST API (`gemini-4-hydrogen`, `thinkingLevel: "LOW"`) ile çalışan üç senaryo: (1) Doğal dilden ses DSP preseti üretimi, (2) Doğal dille kütüphanede anlamsal ses arama, (3) Dosya adından otomatik kategori ve etiket önerisi. API anahtarı bulunmadığında veya ağ erişimi olmadığında deterministik **Çevrimdışı Demo Önizleme** yedeği ile kesintisiz deneyim.
- **Göz Dostu Çift Tema ve Kişiselleştirme:** Windows temasını izleyen `Sistem`, karanlık `Obsidian Koyu` ve parlama yapmayan mat `Yumuşak Krem` temaları; 6 hazır vurgu rengi ve WCAG ≥ 4.5:1 kontrast korumalı özel renk seçici.
- **Android Eşlikçi (Companion) Uygulama Bağlantısı:** Bu dönem projesinin ve canlı sunumun odağı **Windows DevExpress masaüstü uygulaması (`MicBridge.Studio`)** olmakla birlikte, tasarım dili (`StudioPaletteTokens`), tema/vurgu renk sistemi ve ilk 3 slotun (`Slot 1: ▲ Üçgen`, `Slot 2: ■ Kare`, `Slot 3: ★ Yıldız`) **Mobil Favori** eşleşmesi, depoda eşlikçi olarak yer alan Android MicBridge istemcisiyle tam görsel ve kavramsal bütünlük sağlayacak şekilde tasarlanmıştır.

---

## 2. Kullanılan Teknolojiler

Uygulama modern .NET 8 ekosistemi üzerinde, tüm NuGet paket sürümleri sabitlenmiş ve tekrarlanabilir derleme sağlayacak şekilde geliştirilmiştir.

| Katman / Alan | Teknoloji / Kütüphane | Sürüm | Kullanım Amacı |
|---|---|---:|---|
| **Programlama Dili & Çatı** | C# 12 / .NET 8 (`net8.0`, `net8.0-windows`) | 8.0 | Çekirdek iş mantığı, Windows Forms masaüstü barındırma, async/await |
| **Geliştirme Ortamı** | Visual Studio / .NET SDK | 2022+ / .NET 8 | Çözüm yönetimi, derleme, hata ayıklama ve test yürütme |
| **Masaüstü Arayüz (Zorunlu)** | DevExpress WinForms (`DevExpress.Win`, `DevExpress.Win.Charts`, `DevExpress.Win.Reporting`, `DevExpress.Images`) | 26.1.6 | `RibbonControl`, `GridControl`, HTML/CSS `TileView`, `DockManager`, `NavigationFrame`, `XtraReport`, `ChartControl`, `AlertControl`, `OverlayForm`, özel `WXI` `SvgPalette` |
| **Veritabanı & ORM (Zorunlu)** | SQLite + Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`) | 8.0.33 | Code-First ilişkisel veritabanı (5 tablo), Fluent API kısıtları, Generic Repository ve Unit of Work |
| **Ses Motoru & DSP** | NAudio | 2.2.1 | WASAPI / `WaveOutEvent` çıkışı, `WaveInEvent` mikrofon yakalama, 48 kHz `MixingSampleProvider`, `WdlResamplingSampleProvider`, `BiQuadFilter` 3-bant EQ |
| **Yapay Zeka (Zorunlu)** | Google Gemini REST API (`HttpClient`, `System.Text.Json`) | `gemini-4-helium` (`LOW`) / `gemini-3.8-flash-tts` | Doğal dille DSP profil üretimi, anlamsal ses arama, toplu otomatik etiketleme ve gerçek `.wav` seslendirme (TTS) üretimi |
| **Bağımlılık Enjeksiyonu & Yapılandırma** | `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Configuration.Json` | 8.0.1 | Constructor DI, yaşam döngüsü yönetimi, katmanlı `appsettings.json` / `appsettings.local.json` / ortam değişkeni okuma |
| **Birim ve Entegrasyon Testleri** | xUnit, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio` | `2.9.3` / `17.11.1` / `2.8.2` | 44 otomatik test (`CoreSmokeTests`, `DataAccessTests`, `BusinessTests`, `LocalizationTests`) |
| **Sürüm Kontrolü** | Git & GitHub | — | Aşamalı commit geçmişi, gizli anahtar ve veritabanını koruyan `.gitignore` |

> **Veritabanı Seçim Notu:** Dönem projesi yönergesinde Microsoft Access açıkça yasaklandığından, tek dosyada yüksek güvenilirlik, sıfır dış sunucu kurulumu ve tam ilişkisel bütünlük sunan **SQLite + Entity Framework Core Code-First** mimarisi tercih edilmiştir. Veritabanı dosyası (`%LOCALAPPDATA%\MicBridgeStudio\micbridge.db`) ilk çalıştırmada otomatik oluşturulur ve `.gitignore` ile depodan hariç tutulur.

---

## 3. Veritabanı Tasarımı (Tablolar, İlişkiler ve ER Şeması)

MicBridge Studio veritabanı, Entity Framework Core Code-First yaklaşımıyla `MicBridge.DataAccess/Data/AppDbContext.cs` (`L22-95`) içinde Fluent API kurallarıyla yapılandırılmış **5 ilişkili tablodan** oluşur. Tüm varlıklar ortak `BaseEntity` üst sınıfından (`Id` birincil anahtar, `CreatedAt`, `UpdatedAt`, `IsActive`) kalıtım alır.

### 3.1. Varlık-İlişki (ER) Diyagramı

```mermaid
erDiagram
    Categories {
        int Id PK
        string Name UK "Max 80, Required, Unique"
        string Description "Max 500"
        string IconKey "Max 50, Default music"
        string ColorHex "Max 7, #RRGGBB"
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    AudioTracks {
        int Id PK
        string Title "Max 150, Required"
        string FilePath "Max 500, Required"
        double DurationSeconds ">= 0"
        double FileSizeKb ">= 0"
        string Format "Max 16, Required"
        int CategoryId FK "Restrict Delete"
        string Tags "Max 400"
        int PlayCount ">= 0"
        float DefaultVolume "0.0 .. 1.0"
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    SoundboardSlots {
        int Id PK
        int SlotNumber UK "1..12, Unique"
        int AudioTrackId FK "Nullable, SetNull Delete"
        string CustomLabel "Max 60, Nullable"
        string HotkeyChord "Max 32, F1..F12"
        float Volume "0.0 .. 1.0"
        bool TriggersDucking
        bool Loop
        string AccentColorHex "Max 7, Nullable"
        int MobileFavoriteRank "Nullable, 1..3"
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    VoicePresets {
        int Id PK
        string PresetName "Max 80, Required"
        string Description "Max 500"
        float PitchShiftSemitones "-12.0 .. 12.0"
        float GateThresholdDb "-90.0 .. 0.0"
        float EqLowGainDb "-18.0 .. 18.0"
        float EqMidGainDb "-18.0 .. 18.0"
        float EqHighGainDb "-18.0 .. 18.0"
        float LimiterThresholdDb "-24.0 .. 0.0"
        bool IsAiGenerated
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    ActivityLogs {
        int Id PK
        datetime Timestamp "Indexed"
        int ActionType "ActivityActionType Enum"
        string Description "Max 300, Required"
        string Details "Max 2000, Nullable"
        int RelatedEntityId "Nullable"
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    Categories ||--o{ AudioTracks : "1-N (Restrict)"
    AudioTracks |o--o{ SoundboardSlots : "0..1-N (SetNull)"
```

### 3.2. Tablo Özeti, İlişkiler ve Silme Kuralları

| Tablo Adı | Görevi | Önemli Kısıtlar & İndeksler | İlişki ve Silme Davranışı |
|---|---|---|---|
| **`Categories`** | Ses kütüphanesindeki kategorileri, ikon anahtarlarını ve renk kodlarını tutar. | `Name` (Max 80, **Unique Index**), `ColorHex` (`#RRGGBB` doğrulaması) | `1-N` → `AudioTracks` |
| **`AudioTracks`** | Diskteki ses dosyalarının meta verilerini, etiketlerini, varsayılan ses seviyesini ve çalma sayacını saklar. | `Title` (Max 150), `FilePath` (Max 500), `DefaultVolume` (`[0.0, 1.0]`) | `CategoryId` → `Categories.Id` (**`DeleteBehavior.Restrict`**) |
| **`SoundboardSlots`** | 12 Stream Deck slotunun (`F1`–`F12`) atanan ses parçasını, kısayolunu, ducking/loop ayarını ve mobil favori sırasını tutar. | `SlotNumber` (`1..12`, **Unique Index**), `MobileFavoriteRank` (`1..3` veya `null`). Hesaplanan `IsAssigned`, `DisplayLabel`, `MobileFavoriteShape` alanları veritabanında saklanmaz (`Ignore`). | `AudioTrackId` → `AudioTracks.Id` (**`DeleteBehavior.SetNull`**) |
| **`VoicePresets`** | Dahili ve Gemini AI ile üretilen mikrofon DSP profillerini (Pitch, Noise Gate, 3-bant EQ, Limiter) saklar. | `PresetName` (Max 80), tüm DSP parametreleri fiziksel sınırlarla kapsüllenmiş | Bağımsız konfigürasyon tablosu (`IsAiGenerated` bayrağı ile AI üretimleri ayrılır) |
| **`ActivityLogs`** | Ses çalma, slot atama, preset uygulama, AI istemi ve sistem olaylarının kronolojik günlüğünü tutar. | `Timestamp` (**Index**), `ActionType` (`ActivityActionType` enum), `Description` (Max 300) | `RelatedEntityId` ile ilgili kayda gevşek (decoupled) izlenebilirlik sağlar |

#### Silme Davranışlarının (`DeleteBehavior`) Mühendislik Gerekçeleri

- **`Categories → AudioTracks` (`DeleteBehavior.Restrict`, `AppDbContext.cs:52`):** İçinde kayıtlı ses parçası bulunan bir kategorinin yanlışlıkla silinerek kullanıcı kütüphanesinin toplu hâlde kaybolmasını (`Cascade` felaketini) önler. İş katmanı (`CategoryService`), ses içeren kategorinin silinmesine izin vermez ve kullanıcıya anlaşılır bir uyarı döndürür.
- **`AudioTracks → SoundboardSlots` (`DeleteBehavior.SetNull`, `AppDbContext.cs:73`):** 12 adet sabit soundboard slotu (`Slot 1`–`Slot 12`) uygulamanın yapısal iskeletidir. Kütüphaneden bir ses parçası silindiğinde o sesin atandığı slot satırı veritabanından silinmez; yalnızca `AudioTrackId` sütunu `NULL` yapılarak slot güvenli biçimde "Boş Slot" durumuna döner.

### 3.3. Otomatik Tohumlama (`DbInitializer` ve `SampleAudioGenerator`)

Uygulama ilk kez açıldığında boş bir ekran yerine hemen denenebilir, ses çalabilir tam bir stüdyo ortamı sunmak amacıyla `DbInitializer.cs` (`L34-229`) ve `SampleAudioGenerator` çalışır:

- **4 Varsayılan Kategori:** `Reaksiyonlar` (`#10B981`), `Oyun Efektleri` (`#3B82F6`), `Yayın & Bildirim` (`#F59E0B`), `Müzik & Giriş` (`#EC4899`).
- **9 Gerçek WAV Ses Dosyası:** `SampleAudioGenerator`, `%LOCALAPPDATA%\MicBridgeStudio\Samples\` klasörüne programatik olarak gerçek PCM WAV efekt dosyaları sentezler (`Zafer Fanfarı`, `Alkış Çanı`, `Retro Lazer`, `Dramatik Korna`, `Komedi Rimshot`, `Yayın Bildirimi`, `Telsiz Anlaşıldı`, `Oyun Güçlendirme`, `Stüdyo Giriş Pedi`) ve başlangıç çalma istatistikleriyle `AudioTracks` tablosuna kaydeder.
- **12 Soundboard Slotu (`F1`–`F12`):** İlk 9 slot bu parçalara otomatik atanır; Slot 10–12 kullanıcı denemesi için boş bırakılır. Slot 1, 4 ve 6'da `TriggersDucking = true`; Slot 1–3'te `MobileFavoriteRank` sırasıyla `1` (Üçgen), `2` (Kare), `3` (Yıldız) olarak işaretlenir.
- **4 Hazır Ses Preseti:** `Doğal Stüdyo`, `Radyo Spikeri`, `Askeri Telsiz` ve `Sıcak Podcast` (`IsAiGenerated = false`).
- **6 Başlangıç Aktivite Kaydı:** Sistem başlatma, preset uygulama, ses çalma, mobil favori ataması ve AI istemi örnek kayıtları.

> Tabloların tüm sütun tipleri, doğrulama kuralları ve örnek SQL sorguları için ayrıntılı teknik dokümana bakınız: [ER-Diyagrami.md](./ER-Diyagrami.md).

---

## 4. Sınıf Yapısı, Katmanlı Mimari ve OOP İlkeleri

### 4.1. N-Katmanlı (N-Tier) Mimari Akışı

Proje sorumlulukların ayrılması (Separation of Concerns) ve bağımlılıkların tersine çevrilmesi (Dependency Inversion) ilkeleri doğrultusunda 5 ayrı .NET projesine bölünmüştür. Üst katmanlar yalnızca `MicBridge.Core` içinde tanımlı arayüzlere (interfaces) bağımlıdır; somut sınıflar `Program.cs` içindeki DI konteynerinde eşlenir.

```mermaid
flowchart TD
    UI["MicBridge.UI (DevExpress 26.1.6 WinForms)"]
    BUS["MicBridge.Business (Servisler, NAudio DSP, Gemini AI)"]
    DA["MicBridge.DataAccess (EF Core 8.0.33, Repository, UnitOfWork)"]
    CORE["MicBridge.Core (Entities, Interfaces, DTOs, Exceptions, Theme Tokens)"]
    TESTS["MicBridge.Tests (xUnit 2.9.3 — 21 Birim/Entegrasyon Testi)"]
    DB[("SQLite (micbridge.db)")]
    AUDIO["NAudio 2.2.1 (WASAPI / Virtual Cable / 48kHz Mixer)"]
    GEMINI["Google Gemini REST API (gemini-4-hydrogen)"]

    UI --> BUS
    UI --> DA
    UI --> CORE
    BUS --> DA
    BUS --> CORE
    DA --> CORE
    TESTS --> BUS
    TESTS --> DA
    TESTS --> CORE
    DA --> DB
    BUS --> AUDIO
    BUS --> GEMINI
```

### 4.2. Çekirdek Sınıf Diyagramı (UML Özeti)

```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsActive
        +virtual string GetSummary()
    }

    class Category {
        -string _name
        -string _colorHex
        +string Name
        +string ColorHex
        +ICollection~AudioTrack~ AudioTracks
        +override string GetSummary()
    }

    class AudioTrack {
        -string _title
        -float _defaultVolume
        +string Title
        +float DefaultVolume
        +int CategoryId
        +Category? Category
        +override string GetSummary()
    }

    class SoundboardSlot {
        -int _slotNumber
        -float _volume
        +int SlotNumber
        +int? AudioTrackId
        +float Volume
        +bool TriggersDucking
        +int? MobileFavoriteRank
        +override string GetSummary()
    }

    class VoicePreset {
        +string PresetName
        +float PitchShiftSemitones
        +float GateThresholdDb
        +float EqLowGainDb
        +float EqMidGainDb
        +float EqHighGainDb
        +float LimiterThresholdDb
        +bool IsAiGenerated
        +override string GetSummary()
    }

    class ActivityLog {
        +DateTime Timestamp
        +ActivityActionType ActionType
        +string Description
        +override string GetSummary()
    }

    class IRepository~T~ {
        <<interface>>
        +GetByIdAsync(int id)
        +GetAllAsync()
        +FindAsync(predicate)
        +AddAsync(T entity)
        +Update(T entity)
        +Remove(T entity)
    }

    class Repository~T~ {
        #AppDbContext Context
        #DbSet~T~ DbSet
        +virtual GetByIdAsync(int id)
        +virtual GetAllAsync()
    }

    class BaseService~T~ {
        <<abstract>>
        #IUnitOfWork UnitOfWork
        #IRepository~T~ Repository
        +GetByIdAsync(int id)
        +GetAllAsync()
    }

    class IAudioEngineService {
        <<interface>>
        +float MasterVolume
        +bool IsMicMuted
        +PlaySlotAsync(...)
        +StopAll()
        +ApplyVoicePreset(VoicePreset)
    }

    class IAiAssistantService {
        <<interface>>
        +bool IsApiKeyConfigured
        +GenerateVoicePresetAsync(...)
        +SuggestTagsAsync(...)
        +SearchSoundSemanticAsync(...)
    }

    BaseEntity <|-- Category
    BaseEntity <|-- AudioTrack
    BaseEntity <|-- SoundboardSlot
    BaseEntity <|-- VoicePreset
    BaseEntity <|-- ActivityLog
    IRepository~T~ <|.. Repository~T~
    BaseService~T~ --> IRepository~T~
    NAudioEngineService ..|> IAudioEngineService
    GeminiAiService ..|> IAiAssistantService
```

### 4.3. OOP İlkelerinin Kod Tabanındaki Somut Uygulamaları

| OOP İlkesi | Uygulama Biçimi | Doğrulanmış Kod Referansları |
|---|---|---|
| **Kalıtım (Inheritance)** | Ortak denetim ve kimlik alanları `BaseEntity`'de; CRUD mantığı `Repository<T>` ve `BaseService<T>` sınıflarında; tema farkındalığı `BaseStudioForm`'da; alan istisnaları `MicBridgeException`'da toplanmıştır. | `BaseEntity.cs:9` → `Category.cs:10`, `AudioTrack.cs:11`, `SoundboardSlot.cs:11`, `VoicePreset.cs:9`, `ActivityLog.cs:10`; `Repository.cs:17` → `AudioTrackRepository.cs:16`, `SoundboardSlotRepository.cs:17`, `CategoryRepository.cs:14`; `BaseService.cs:16` → 5 iş servisi; `BaseStudioForm.cs:13` → `MainStudioRibbonForm.cs:37`; `XtraReport` → `StudioUsageReport.cs:20`; `MicBridgeException.cs:8` → 5 alt istisna sınıfı |
| **Kapsülleme ve Doğrulama (Encapsulation)** | Özel destek alanları (`private` backing fields) üzerinden setter doğrulaması yapılır; geçersiz ses düzeyi, slot numarası, HEX renk kodu veya DSP aralığı nesne daha oluşturulurken engellenir. | `Category.cs:19-82` (`Name`, `ColorHex` regex), `AudioTrack.cs:22-148` (`DefaultVolume` `[0,1]` → `InvalidAudioVolumeException`), `SoundboardSlot.cs:27-156` (`SlotNumber` `1..12`, `MobileFavoriteRank` `1..3`), `VoicePreset.cs:20-104` (`ValidateRange`: Pitch `-12..12`, Gate `-90..0`, EQ `-18..18`, Limiter `-24..0`) |
| **Çok Biçimlilik (Polymorphism)** | Sanal metotların alt sınıflarca ezilmesi (`virtual`/`override`) ve aynı arayüzün farklı sınıflarca uygulanmasıyla tek tip çağrılar farklı davranışlar üretir. | `BaseEntity.GetSummary()` (`BaseEntity.cs:30`) → 5 varlıkta `override` (`Category.cs:86`, `AudioTrack.cs:168`, `SoundboardSlot.cs:173`, `VoicePreset.cs:106`, `ActivityLog.cs:42`); `Repository<T>` sanal sorgularının `.Include()` ile ezilmesi (`AudioTrackRepository.cs:23`, `SoundboardSlotRepository.cs:24`); `IStudioThemeAware.ApplyTheme` (`MainStudioRibbonForm.cs:997` + 7 kullanıcı kontrolü); NAudio `ISampleProvider` (`StudioDspSampleProvider.cs:13`, `MeteringSampleProvider.cs:10`) |
| **Arayüzler ve Soyutlama (Interfaces)** | Veri erişimi, iş servisleri, ses motoru, yapay zeka, bildirim ve tema yönetimi toplam **11 arayüz** ile soyutlanmıştır. Bu sayede birim testlerinde gerçek ses kartı veya ağ olmadan test çiftleri (fakes) kullanılabilmektedir. | `MicBridge.Core/Interfaces/`: `IRepository<T>` (`:13`), `IUnitOfWork` (`:11`), `IAudioEngineService` (`:14`), `IAiAssistantService` (`:13`), `IAudioTrackService` (`:12`), `ICategoryService` (`:11`), `ISoundboardService` (`:11`), `IVoicePresetService` (`:11`), `IActivityLogService` (`:13`), `INotificationService` (`:6`); `MicBridge.UI/Theme/IStudioThemeAware.cs:8` |
| **Generic Yapılar ve Koleksiyonlar** | Tip kısıtlı generic sınıflar (`where T : BaseEntity`) ve iş parçacığı güvenli / veri bağlamalı koleksiyonlar kullanılır. | `IRepository<T> where T : BaseEntity` (`IRepository.cs:13`), `Repository<T>` (`Repository.cs:17`), `BaseService<T>` (`BaseService.cs:16`), `ConcurrentDictionary<Type, object>` (`UnitOfWork.cs:17`), `ConcurrentDictionary<int, SlotVoiceHandle>` (`NAudioEngineService.cs:42`), `BindingList<SoundboardPadViewModel>` (`SoundboardPanelControl.cs:45`), `BindingList<TrackRowViewModel>` (`LibraryGridControl.cs:278`) |
| **Özel İstisna Yönetimi (Custom Exceptions)** | Teknik hatalar kullanıcı dostu alan istisnalarına dönüştürülür ve arayüzde DevExpress `AlertControl` bildirimleriyle gösterilir. | `MicBridgeException`, `AudioFileNotFoundException`, `SlotAlreadyAssignedException`, `InvalidAudioVolumeException`, `AiServiceUnavailableException`, `EntityValidationException`; UI yakalamaları: `AiStudioControl.cs:733,831,934`, `LibraryGridControl.cs:359,404`, `DevExpressNotificationService.cs:15,22,82` |
| **Bağımlılık Enjeksiyonu (DI)** | Tüm servisler, DbContext, HttpClient ve bildirim altyapısı `Microsoft.Extensions.DependencyInjection` ile merkezi olarak kurulur. | `Program.cs:155-185`, `DataAccessServiceCollectionExtensions`, `BusinessServiceCollectionExtensions` |

> Tüm katmanların detaylı UML sınıf diyagramları için [UML-Sinif-Diyagrami.md](./UML-Sinif-Diyagrami.md), OOP ilkelerinin kod örnekleriyle açıklamaları için [OOP-Kavramlari.md](./OOP-Kavramlari.md) belgelerine bakınız.

---

## 5. Ekran Görüntüleri ile Uygulamanın Tanıtımı

Uygulamanın ana penceresi (`MainStudioRibbonForm`, `1340 × 840` sabit stüdyo çerçevesi), üstte DevExpress `RibbonControl` (6 sayfa: *Canlı Stüdyo*, *Soundboard*, *Kütüphane*, *AI Asistanı*, *Raporlar*, *Ayarlar*), altında hızlı sekme çubuğu (`NavigationFrame` ile *Soundboard*, *Kütüphane*, *AI Asistanı*, *Ayarlar*), sağda sabitlenebilir `DockPanel` **Canlı Mikser & DSP** ve altta **Hızlı Kütüphane (Soundboard'a Sürükle & Bırak)** çekmecesiyle profesyonel bir yayın masası düzeni sunar.

### 5.1. Obsidian Koyu Temada 12 Slotlu Soundboard ve Canlı Mikser

![Obsidian Koyu Soundboard ve Canlı Mikser](./screenshots/01_dark_soundboard.png)

*Şekil 1: Obsidian Koyu temada (`#09090B` / `#111114` / `#10B981`) 4×3 Soundboard, Mobil Favori rozetleri, Canlı Mikser, 24-segment LED VU Metre ve Mikrofon Aç/Kapa Sesi seçicileri.*

- **4×3 Stream Deck Pad Izgarası:** DevExpress `GridControl` + HTML/CSS şablonlu `TileView` üzerinde 12 geniş pad kartı yer alır. Her kartta üst kategori renk şeridi, slot numarası (`01`–`12`), kısayol rozeti (`F1`–`F12`), başlık, kategori, süre ve aktifse `DUCK` rozeti bulunur. İlk üç slotta Android eşlikçi uygulamayla ortak kullanılan **Mobil Favori** simgeleri (`▲ F1`, `■ F2`, `★ F3`) görüntülenir.
- **Sağ Canlı Mikser & DSP (`LiveMixerPanelControl`):** Çıkış cihazı / Sanal Ses Kablosu ve giriş mikrofonu seçimi, Canlı Monitör (Mic → Çıkış) anahtarı, çift tamponlu 24 segmentli LED VU metreler (`MİKROFON GİRİŞİ` ve `ANA ÇIKIŞ / SANAL KABLO`), Ducking durum rozeti, **Mikrofon AÇIK / Efektler AKTİF** hızlı düğmeleri ve **Mikrofon Aç / Kapa Sesi (Unmute / Mute)** seçicileri yer alır.

### 5.2. Göz Dostu Mat Yumuşak Krem Tema (`WXI` Özel `SvgPalette`)

![Yumuşak Mat Krem Tema Soundboard](./screenshots/02_cream_soundboard.png)

*Şekil 2: Parlamasız mat Yumuşak Krem teması (`#DFD9CE` zemin, `#EAE5DC` yüzey, `#D5CEC1` ikincil yüzey) — Ribbon, başlık çubuğu, durum çubuğu ve kartların tamamında sıfır parlak beyaz (`#FFFFFF`).*

Uzun süreli kullanımda göz yorgunluğunu azaltmak için aydınlık tema saf beyaz yerine sıcak mat yulaf/krem tonlarıyla (`#DFD9CE` / `#EAE5DC` / `#D5CEC1`) tasarlanmıştır. DevExpress `WXI` skininin 45 renk token'ının tamamı programatik olarak eşlendiği için başlık çubuğu, Ribbon şeridi, sekmeler, kartlar ve alt durum çubuğu uçtan uca tek bir mat yüzey bütünlüğü sunar. Vurgu rengi krem zemin üzerinde okunabilirlik için WCAG ≥ 4.5:1 kontrast korumasıyla koyu zümrüt yeşiline (`#065F46`) uyarlanır.

### 5.3. 6 Hazır Vurgu Rengi ve Canlı Renk Uyarlaması (Mavi Vurgu Örneği)

![Yumuşak Krem Tema — Mavi Vurgu Rengi](./screenshots/03_cream_soundboard_blue.png)

*Şekil 3: Yumuşak Krem teması üzerinde 6 hazır vurgu renginden Mavi (`#2563EB`) seçildiğinde Ribbon, sekmeler, Mobil Favori rozetleri ve Canlı Mikser kontrollerinin tek tıkla güncellenmesi.*

Kullanıcı Ribbon üzerindeki *Tema & Vurgu Rengi* grubundan veya *Ayarlar* sekmesinden 6 günlük hazır vurgu renginden (**Yeşil `#10B981`**, **Mavi `#2563EB`**, **Turkuaz `#0D9488`**, **Mor `#7C3AED`**, **Turuncu `#D97706`**, **Kırmızı `#DC2626`**) birini ya da özel bir HEX renk kodunu seçebilir. `StudioThemeManager.ThemeChanged` olayı tüm `IStudioThemeAware` kontrolleri yeniden boyayarak anında görsel senkronizasyon sağlar.

### 5.4. Ses Kütüphanesi (`LibraryGridControl` — DevExpress `GridControl`)

![Ses Kütüphanesi — DevExpress GridControl](./screenshots/04_cream_library.png)

*Şekil 4: DevExpress `GridControl` / `GridView` tabanlı Ses Kütüphanesi — anlık arama (`FindPanel`), sütun başlığıyla gruplama, satır içi ön dinleme, CRUD araç çubuğu ve Excel/PDF dışa aktarımı.*

Ses Kütüphanesi ekranı tüm `AudioTracks` kayıtlarını zengin bir DevExpress `GridControl` içinde listeler:
- **Hızlı Aksiyon Çubuğu:** `+ Yeni Ses Ekle`, `Düzenle`, `Sil`, `Kategoriler` (kategori CRUD yöneticisi), `Excel` ve `PDF` dışa aktarım düğmeleri.
- **Satır İçi Ön Dinleme ve Sürükle-Bırak:** Her satırın solundaki `▶` (`Dinle`) düğmesiyle ses parçası doğrudan dinlenebilir; herhangi bir satır fareyle sürüklenerek Soundboard slotuna bırakıldığında atama anında veritabanına kaydedilir.
- **Canlı Arama ve Gruplama:** `FindPanel` üzerinden başlık, etiket veya kategoriye göre anında filtreleme yapılabilir; sütun başlığı üst alana sürüklenerek kategoriye göre gruplanabilir.

### 5.5. Google Gemini AI Ses Stüdyosu (Yumuşak Krem & Obsidian Koyu)

![Google Gemini AI Ses Stüdyosu — Yumuşak Krem](./screenshots/05_cream_ai.png)

*Şekil 5: Google Gemini AI Ses Stüdyosu (Yumuşak Krem) — 3 AI senaryo sekmesi, hızlı örnek istem butonları, 6 DSP parametresini gösteren `ProgressBarControl` göstergeleri ve Çevrimdışı Demo desteği.*

![Google Gemini AI Ses Stüdyosu — Obsidian Koyu](./screenshots/06_dark_ai.png)

*Şekil 6: Google Gemini AI Ses Stüdyosu (Obsidian Koyu) — karanlık stüdyo temasında canlı DSP önizleme ve tek tıkla "Stüdyoya Uygula & Kaydet" akışı.*

`AiStudioControl`, Google Gemini REST API (`gemini-4-hydrogen`, `thinkingLevel: "LOW"`) ile çalışan üç senaryoyu sekmeli tek bir merkezde toplar:
1. **Ses Efekti Üretici (DSP Preset):** Kullanıcının serbest metin tarifini (ör. *"Askeri telsiz pilotu"* veya *"Sıcak gece radyo spikeri"*) katı JSON şemasıyla 6 DSP parametresine (`Pitch Shift`, `Noise Gate`, `EQ Low`, `EQ Mid`, `EQ High`, `Limiter`) dönüştürür, sağ panelde görsel çubuklarla önizletir ve tek tıkla veritabanına (`VoicePresets`, `IsAiGenerated = true`) kaydedip canlı ses motoruna uygular.
2. **Akıllı Ses Arama (Semantic):** Kütüphanedeki başlık, kategori ve etiketleri bağlamsal olarak değerlendirerek doğal dil sorgusuna en uygun sesleri güven puanı (`ConfidenceScore`) ve Türkçe gerekçesiyle sıralar.
3. **Otomatik Kategori & Etiket:** Dosya adı veya başlık üzerinden uygun kategori ve `#etiket` önerileri üretir.

Uzun süren API çağrılarında DevExpress `OverlayForm` (`SplashScreenManager.ShowOverlayForm`) yarı saydam yükleme katmanı gösterilir; API anahtarı yapılandırılmadığında kullanıcı üstteki durum rozetiyle bilgilendirilir ve tüm 3 senaryoyu **Çevrimdışı Demo Önizle** (`GeminiAiFallback`) ile kesintisiz deneyimleyebilir.

### 5.6. Ayarlar & Görünüm Ekranı (`SettingsPanelControl`) ve `XtraReport` PDF Raporlama

- **Ayarlar & Görünüm Modülü (`SettingsPanelControl.cs`):** Güncel Aralık 2026 derlemesinde eklenen 4. gezinti sekmesi (`Ayarlar`) ve `Ayarlar` Ribbon sayfası, Android eşlikçi uygulamadaki görünüm ayarlarıyla birebir parite sunar. Kullanıcı **Sistem** (Windows `AppsUseLightTheme` kayıt defteri anahtarını izler), **Obsidian Koyu** veya **Yumuşak Krem** modlarını seçebilir; 6 hazır vurgu rengi, DevExpress `ColorPickEdit` renk seçicisi veya manuel `#RRGGBB` girişi ile rengini özelleştirebilir. Alt kartta aktif tema, kontrast korumalı renk kodu, canlı **WCAG kontrast oranı** (`Surface` ve `Surface2` için hedef ≥ 4.50:1) ve kalıcı ayar dosyası yolu (`%LOCALAPPDATA%\MicBridgeStudio\studio-settings.json`) şeffaf biçimde gösterilir. *(Not: Yukarıdaki 6 ekran görüntüsü 27 Kasım tarihli görsel doğrulama çekiminden alındığından `Ayarlar` sekmesi 29 Kasım güncellemesiyle eklenmiştir.)*
- **DevExpress `XtraReport` PDF Raporlama (`StudioUsageReport.cs`):** *Raporlar* Ribbon sayfasından açılan A4 boyutundaki programatik `XtraReport`, koyu Obsidian üst başlık şeridi, 4 KPI özet kartı (toplam ses, atanmış slot, toplam çalma, aktif preset), 12 slotlu Soundboard haritası ve eksiksiz ses kütüphanesi envanter tablosunu içerir; tek tıkla önizlenebilir, yazdırılabilir veya PDF olarak dışa aktarılabilir.

---

## 6. Karşılaşılan Zorluklar ve Çözümleri

Geliştirme sürecinde karşılaşılan gerçek teknik problemler ve uygulanan mühendislik çözümleri aşağıda özetlenmiştir:

| # | Karşılaşılan Zorluk | Kök Neden | Uygulanan Çözüm |
|---|---|---|---|
| **1** | **DevExpress `WXI` aydınlık temasında Ribbon, başlık çubuğu ve editörlerin parlak beyaz (`#FFFFFF`) kalması** | `WXI` skininin yerleşik `Calmness` paleti bazı yüzey (`Background 200`, `Edit Background 0`) token'larını saf beyaza yakın tanımlıyordu; kontrol bazlı `BackColor` atamaları Ribbon kromunu ve pencere başlığını etkilemiyordu. | `StudioThemeManager.ApplyDevExpressWxiPalette` (`StudioThemeManager.cs:157-260`) içinde `Calmness`/`Darkness` paleti klonlanarak **45 WXI `SvgPalette` renk token'ının tamamı** programatik olarak mat krem (`#DFD9CE`, `#EAE5DC`, `#D5CEC1`) veya Obsidian paletine eşlendi ve `skin.CustomSvgPalettes` içine dinamik kaydedildi. |
| **2** | **Farklı örnekleme hızı (44.1 kHz / 48 kHz) ve kanal sayısındaki (mono/stereo) seslerin mikserde hata vermesi** | NAudio `MixingSampleProvider`, kendisine bağlanan tüm girişlerin birebir aynı `WaveFormat` (aynı örnekleme hızı, kanal sayısı ve 32-bit IEEE float) formatında olmasını zorunlu kılar. | `SlotVoiceHandle` (`SlotVoiceHandle.cs:41-61`) içinde evrensel bir dönüştürme boru hattı kuruldu: mono akışlar `MonoToStereoSampleProvider`, 2'den fazla kanallılar `MultiplexingSampleProvider` ve farklı hızdakiler `WdlResamplingSampleProvider` ile tek tip **48 kHz stereo IEEE float** formatına normalize edildi. |
| **3** | **Sekmeler arası geçişte gecikme ve gereksiz veritabanı sorguları** | DevExpress `NavigationFrame` varsayılan geçiş animasyonu ve her sekme değişiminde tüm tabloların yeniden sorgulanması UI akıcılığını düşürüyordu. | `NavigationFrame.AllowTransitionAnimation = DefaultBoolean.False` olarak kapatıldı; yalnızca veri değişikliği olayları (`LibraryChanged`, `SoundboardChanged`) tetiklendiğinde ilgili kontroller önbellekli biçimde yenilendi. |
| **4** | **Gemini 4 düşünme (reasoning) modellerinin JSON ayrıştırıcısını bozması ve Free Tier kota farkları** | Gemini 4 modellerinin yanıt zarfında `"thought": true` işaretli akıl yürütme metinleri ilk parça olarak dönebiliyor; ayrıca bazı modeller (`gemini-4-neon`) Free Tier'da HTTP 429 kota sınırına takılabiliyordu. | `GeminiAiService.ExtractModelTextFromGeminiEnvelope` (`GeminiAiService.cs:322-391`) `"thought": true` parçalarını atlayıp yalnızca gerçek JSON yanıtını alacak ve Markdown kod çitlerini (`UnwrapJsonText`) temizleyecek şekilde yazıldı. Varsayılan model `gemini-4-hydrogen` + `thinkingLevel: "LOW"` olarak yapılandırıldı; ağ/kota hataları `AiServiceUnavailableException` ile yakalanıp `GeminiAiFallback` çevrimdışı demo moduna güvenli geçiş sağlandı. |
| **5** | **DevExpress `GridViewMenu` / `DXPopupMenu` tip uyumu ve WinForms `&` karakterinin alt çizgiye dönüşmesi** | Sağ tık menülerinde DevExpress menü türlerinin ayrımı ve WinForms etiketlerinde tek `&` karakterinin klavye kısayolu (mnemonic) olarak yorumlanması görsel/derleme sorunlarına yol açtı. | `SoundboardPanelControl` içinde standart `BarManager` + `PopupMenu` kullanıldı; `LibraryGridControl` sağ tık menüsü `DXPopupMenu` öğeleriyle uyumlu kuruldu; arayüz başlıklarında `&` karakteri çiftlenerek (`&&`, ör. `"GÖRÜNÜM ÖZETİ && KALICILIK"`, `SettingsPanelControl.cs:178`) doğru görüntülenmesi sağlandı. |
| **6** | **Gemini API anahtarının ve yerel SQLite veritabanının GitHub deposuna sızma riski** | Geliştirme sırasında kullanılan kişisel API anahtarı veya yerel `micbridge.db` dosyasının yanlışlıkla commit edilmesi güvenlik ve proje yönergesi ihlali oluşturacaktı. | `Program.cs:98-111` içinde çok katmanlı yapılandırma kuruldu: `appsettings.json` yalnızca boş şablon tutar; gerçek anahtar `.gitignore` kapsamındaki `%LOCALAPPDATA%\MicBridgeStudio\appsettings.local.json` dosyasından veya `GEMINI_API_KEY` ortam değişkeninden okunur. Ayrıca `*.db`, `*.sqlite`, `appsettings.local.json` ve `*.env` kalıpları `.gitignore` ile korundu. |

---

## 7. Sonuç, Akademik Dürüstlük Beyanı ve Kaynaklar

### 7.1. Genel Değerlendirme ve Test Sonuçları

**MicBridge Studio**, 2. Sınıf Nesne Tabanlı Programlama dönem projesi için belirlenen tüm fonksiyonel, mimari, veritabanı, DevExpress arayüz ve yapay zeka gereksinimlerini karşılayan, gerçek zamanlı ses işleyebilen eksiksiz bir masaüstü yazılımı olarak tamamlanmıştır.

Projenin iş kuralları, varlık doğrulamaları, veritabanı silme davranışları, DSP zinciri ve Gemini AI JSON ayrıştırıcısı **xUnit 2.9.3** altında yazılan **21 otomatik testin tamamından başarıyla geçmiştir (21/21)**:

| Test Sınıfı | Test Sayısı | Doğrulanan Kapsam |
|---|:---:|---|
| `CoreSmokeTests` (`CoreSmokeTests.cs:11`) | 6 | `BaseEntity` / `GetSummary()` çok biçimliliği, `AudioTrack`/`SoundboardSlot`/`VoicePreset` kapsülleme ve aralık doğrulamaları, özel istisnalar, tema kontrast/palet yardımcıları |
| `DataAccessTests` (`DataAccessTests.cs:17`) | 3 | SQLite bellek-içi/dosya `AppDbContext`, `DbInitializer` tohumlama bütünlüğü, `DeleteBehavior.Restrict` ve `DeleteBehavior.SetNull` doğrulamaları |
| `BusinessTests` (`BusinessTests.cs:27`) | 12 | `CategoryService`, `AudioTrackService`, `SoundboardService`, `VoicePresetService`, `StudioDspSampleProvider` (bypass/ducking/limiter), `GeminiAiService` JSON ayrıştırma ve hata yönetimi |
| **Toplam** | **21** | **%100 Başarılı (`dotnet test`)** |

### 7.2. Kazanımlar ve Gelecek Geliştirmeler

Bu proje sürecinde katmanlı mimari kurulumu, Entity Framework Core Fluent API ile ilişkisel bütünlük tasarımı, DevExpress `WXI` tema özelleştirmesi, NAudio ile gerçek zamanlı 48 kHz ses miksleme/DSP zinciri ve REST tabanlı büyük dil modeli (LLM) çıktılarının katı JSON doğrulamasıyla masaüstü yazılıma entegrasyonu konularında doğrudan mühendislik deneyimi kazanılmıştır.

Gelecek sürümlerde Windows masaüstü uygulamasının Android eşlikçi uygulamayla yerel ağ (LAN/USB) üzerinden canlı ses ve 3 favori buton sinyallerini doğrudan eşzamanlaması, kullanıcı tanımlı birden fazla Soundboard sayfası ve küresel sistem düzeyi kısayol kayıtları eklenebilir.

### 7.3. Akademik Dürüstlük ve Yapay Zeka Kullanım Beyanı (Föy Madde 8)

Dönem Projesi Föyü Madde 8 gereği, bu projede yapay zeka teknolojilerinin kullanımı şeffaf biçimde beyan edilmektedir:

1. **Uygulama İçi Yapay Zeka Entegrasyonu:** MicBridge Studio, proje şartnamesinin zorunlu bileşeni olarak Google Gemini REST API'yi (`gemini-4-hydrogen`, `HttpClient`) ses DSP preseti üretme, anlamsal ses arama ve otomatik kategori/etiket önerme amaçlarıyla çalışma zamanında kullanmaktadır.
2. **Geliştirme Sürecinde Yapay Zeka Desteği:** Projenin geliştirilmesi sırasında mimari alternatiflerin değerlendirilmesi, DevExpress `WXI` `SvgPalette` token eşlemelerinin araştırılması, kod inceleme, hata ayıklama (debugging), birim test senaryolarının çeşitlendirilmesi ve teknik dokümantasyon/diyagram taslaklarının düzenlenmesi aşamalarında yapay zeka destekli geliştirme araçlarından yararlanılmıştır.
3. **Bireysel Sahiplik ve Doğrulama:** Üretilen veya önerilen tüm kaynak kodları, veritabanı şemaları, diyagramlar ve rapor içeriği geliştirici tarafından satır satır incelenmiş; proje mimarisine göre uyarlanmış, `dotnet build` ve `dotnet test` (21/21) ile derlenip doğrulanmış ve canlı masaüstü uygulamasında bizzat çalıştırılarak test edilmiştir.

### 7.4. GitHub Deposu ve Teknik Kaynaklar

- **Proje GitHub Deposu:** [https://github.com/Myusufbasci/MicBridge.Studio](https://github.com/Myusufbasci/MicBridge.Studio) *(Aktif C# Çözümü: `MicBridge.Studio/`)*
- **İlgili Teknik Dokümanlar:**
  - [Veritabanı ve ER Diyagramı](./ER-Diyagrami.md)
  - [UML Sınıf ve Mimari Diyagramları](./UML-Sinif-Diyagrami.md)
  - [OOP İlkeleri ve Kod Referansları](./OOP-Kavramlari.md)
- **Resmi Kaynaklar:**
  1. Microsoft Learn — *.NET 8 & C# 12 Documentation*, [https://learn.microsoft.com/dotnet/](https://learn.microsoft.com/dotnet/)
  2. Microsoft Learn — *Entity Framework Core 8 (SQLite Provider & Fluent API)*, [https://learn.microsoft.com/ef/core/](https://learn.microsoft.com/ef/core/)
  3. DevExpress Documentation — *WinForms Controls 26.1 (RibbonControl, GridControl, TileView, WXI Skin & SvgPalette, XtraReports)*, [https://docs.devexpress.com/WindowsForms/](https://docs.devexpress.com/WindowsForms/)
  4. NAudio — *Audio and MIDI Library for .NET (`MixingSampleProvider`, `BiQuadFilter`, WASAPI)*, [https://github.com/naudio/NAudio](https://github.com/naudio/NAudio)
  5. Google AI for Developers — *Gemini API REST Documentation (`generateContent`, Structured JSON & Thinking Config)*, [https://ai.google.dev/gemini-api/docs](https://ai.google.dev/gemini-api/docs)
  6. xUnit.net — *Unit Testing Framework for .NET*, [https://xunit.net/](https://xunit.net/)
