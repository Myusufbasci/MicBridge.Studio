# MicBridge Studio — Dönem Projesi Yazılı Rapor Taslağı

---

# 1. KAPAK

**T.C.**  
**[EKLENECEK: Üniversite Adı]**  
**[EKLENECEK: Fakülte Adı]**  
**[EKLENECEK: Bilgisayar Mühendisliği / Yazılım Mühendisliği Bölümü]**  

<br><br>

### NESNE TABANLI PROGRAMLAMA DÖNEM PROJESİ RAPORU

<br>

## **MicBridge Studio**
### C# & DevExpress WinForms Akıllı Ses Kartı, Soundboard ve Ses Efekti Yönetim Sistemi

<br><br>

**Dersi Veren Öğretim Elemanı:** [EKLENECEK: Unvan Ad Soyad]  

<br>

**Öğrenci Bilgileri:**
- **Adı Soyadı:** [EKLENECEK: Öğrenci Adı Soyadı]
- **Öğrenci Numarası:** [EKLENECEK: Öğrenci Numarası]
- **Ders Kodu ve Şubesi:** [EKLENECEK: Ders Kodu / Şube]
- **Teslim Tarihi:** [EKLENECEK: Gün / Ay / Yıl]

<br><br>

---

# 2. ÖZET VE AMAÇ

### 2.1. Projenin Amacı ve Vizyonu
Canlı yayıncılar, içerik üreticileri, podcast yayıncıları, çevrimiçi toplantı katılımcıları ve oyuncular (Discord, OBS, Zoom, Teams vb.); yayın veya oyun esnasında dinleyicilere anlık ses efektleri (soundboard jingle, reaksiyon sesi) dinletmek ve mikrofon ses kalitesini anlık filtrelerle (gürültü kapısı, ekolayzer, perde kaydırma, limiter) iyileştirmek istemektedir. Ancak geleneksel yazılımlar ya yüksek lisans ücretlerine tabidir ya da karmaşık, oyun sırasında kullanımı zor arayüzlere sahiptir.

**MicBridge Studio**, modern masaüstü yazılım geliştirme standartlarına uygun olarak tasarlanmış; Windows üzerinde sanal ses kablosu (Virtual Audio Cable) aracılığıyla mikrofon girişini ve soundboard oynatıcısını tek bir profesyonel stüdyo mikserinde birleştiren akıllı bir ses kartı ve otomasyon sistemidir.

Sistem iki tamamlayıcı pencere üzerinden sunulmaktadır:
1. **Deck Penceresi (380x600):** Görev çubuğunun hemen üzerinde duran, her zaman üstte olan ve oyunun odağını çalmayan (`WS_EX_NOACTIVATE`) hızlı erişim konsoludur. Harici Android eşlikçi uygulamasındaki 3 buton ile birebir eşleşen 3 favori slotu, tek tıkla kütüphaneden arama/çalma listesini, ses seviyesi kaydırıcılarını ve canlı VU seviye göstergelerini barındırır.
2. **Stüdyo Yönetim Penceresi (1100x680):** Sol menüde `AccordionControl` gezintisi ile Kütüphane, Favoriler, Ses Efektleri, AI Asistanı, Raporlar ve Ayarlar sayfalarına erişim sağlayan sabit boyutlu merkezi yönetim konsoludur.

Projenin temel hedefleri şunlardır:
1. **Düşük Gecikmeli Ses Karıştırma ve Sanal Yönlendirme:** NAudio ve Windows WASAPI altyapısını kullanarak canlı mikrofon sesi ile diskteki ses efektlerini sıfır çakışmayla mikslemek (48 kHz float stereo) ve üçüncü parti uygulamaların mikrofon olarak algılayabileceği sanal ses aygıtına ("CABLE Input") kesintisiz aktarmak.
2. **Akıllı Mikrofon Ducking Desteği:** Bir soundboard efekti veya favori ses tetiklendiğinde mikrofondan gelen sesin seviyesini otomatik olarak kısarak (ducking) sesteki bozulmaları ve karmaşayı önlemek.
3. **Kapsamlı Veri Yönetimi (CRUD & Raporlama):** SQLite ve Entity Framework Core Code-First kullanarak ses dosyalarını, kategorileri, etiketleri ve kullanım loglarını ilişkisel bir veritabanında saklamak; DevExpress GridControl ve XtraReport ile profesyonel raporlar üretmek.
4. **Yapay Zeka (AI) Destekli Akıllı Asistan:** Google Gemini REST API entegrasyonu ile doğal dille tarif edilen ses efekt parametrelerini (preset) otomatik üretmek, ses dosyalarına akıllı etiketler önermek ve doğal dil sorgularıyla kütüphanede anlamsal ses araması (semantic search) gerçekleştirmek.
5. **Nesne Yönelimli Programlama (OOP) Prensiplerine Tam Uyum:** Kapsülleme (encapsulation), kalıtım (inheritance), çok biçimlilik (polymorphism), arayüzler (interfaces), generic yapılar ve özel hata sınıflarıyla akademik düzeyde temiz bir N-Katmanlı mimari sunmak.

### 2.2. Projenin Kapsamı
- 3 favori slot (Android eşlikçi uygulaması ile eşleşen) ve Deck penceresi üzerinden tek tıkla ses çalma, durdurma, ses seviyesi ve döngü kontrolü.
- Kütüphanedeki tüm ses parçalarını tek tıkla çalabilme, aynı anda birden çok parça çalabilme ve "Tümünü Durdur" panik butonu ile tüm sesleri anında kesebilme.
- Sistem çapı kısayollar (Global Hotkeys): Windows `RegisterHotKey` ile `Ctrl+Shift+M` (Deck aç/kapat) ve `Ctrl+Alt+1..3` (favorileri tetikleme).
- WAV, MP3 ve FLAC formatlarındaki seslerin kütüphaneye aktarımı, dalga formu (waveform) görselleştirmesi ve kategorizasyonu.
- Gerçek zamanlı ses filtreleri: Noise Gate (gürültü engelleme), 3-Bant Parametrik EQ, Pitch Shift (perde değiştirme), Peak Limiter ve tepe göstergesi (VU metreler).
- Kullanım istatistikleri ve envanter dökümünün DevExpress XtraReport ile PDF'e aktarılması.

---

# 3. KULLANILAN TEKNOLOJİLER

Projede endüstri standardı modern kütüphaneler ve kesin sürüm numaraları kullanılmıştır:

| Kategori | Teknoloji / Kütüphane | Sürüm | Kullanım Amacı ve Gerekçesi |
|---|---|---|---|
| **Programlama Dili** | C# | 12.0 | Tip güvenliği, kayıt sınıfları (record), desen eşleme (pattern matching), modern dil yetenekleri. |
| **Çalışma Zamanı** | .NET | 8.0 (`net8.0-windows`) | Yüksek performanslı LTS (Long Term Support) masaüstü çalışma platformu. |
| **Kullanıcı Arayüzü** | DevExpress WinForms | 26.1.6 | AccordionControl, NavigationFrame, GridControl, TrackBarControl, ProgressBarControl, XtraReport, XtraMessageBox, The Bezier skin ve MicBridge Matte SVG paleti. |
| **Veritabanı Motoru** | SQLite | 3.x | Dosya tabanlı, sunucusuz, taşınabilir ve yerel ilişkisel veritabanı. |
| **ORM Çatısı** | Entity Framework Core | 8.0.33 | Code-First mimarisi, Fluent API ilişki ve kaskad kuralları, otomatik veritabanı göçleri (Migrations). |
| **Ses İşleme Motoru** | NAudio | 2.2.1 | Windows WASAPI donanım yakalama/yürütme, 32-bit float mikser, ses filtreleri ve format dönüştürme. |
| **Yapay Zeka API** | Google Gemini REST API | `gemini-2.5-flash` | `HttpClient` ve `System.Text.Json` ile JSON şeması doğrulamalı akıllı preset, etiket ve anlamsal arama. |
| **Birim Test Çatısı** | xUnit | 2.9.3 | Katmanların, iş servislerinin, ses grafiğinin ve doğrulama kurallarının test edilmesi (150 test). |
| **Sürüm Kontrolü** | Git & GitHub | — | Aşamalı commit geçmişi, hassas anahtarları ve yerel veritabanını gizleyen `.gitignore` yönetimi. |

---

# 4. VERİTABANI TASARIMI (ER ŞEMASI VE İLİŞKİLER)

### 4.1. Varlık-İlişki (ER) Diyagramı

```mermaid
erDiagram
    Categories ||--o{ AudioTracks : "kategoriye sahiptir (1:N, Restrict)"
    AudioTracks ||--o{ AudioTrackTags : "ilişkilendirilir (1:N, Cascade)"
    Tags ||--o{ AudioTrackTags : "etiketler (1:N, Cascade)"
    AudioTracks ||--o{ SoundboardSlots : "slota atanır (1:N, SetNull)"
    AudioTracks ||--o{ ActivityLogs : "günlüğe işlenir (1:N, SetNull)"

    Categories {
        int Id PK
        string Name UK
        string Description
        string IconKey
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    AudioTracks {
        int Id PK
        string Title
        string FilePath
        double DurationSeconds
        long FileSizeKb
        string Format
        int CategoryId FK
        int PlayCount
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    Tags {
        int Id PK
        string Name UK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    AudioTrackTags {
        int AudioTrackId PK,FK
        int TagId PK,FK
    }

    SoundboardSlots {
        int Id PK
        int SlotNumber UK
        int AudioTrackId FK
        string HotkeyChord
        float Volume
        bool TriggersDucking
        bool Loop
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    VoicePresets {
        int Id PK
        string PresetName
        double PitchShiftSemitones
        double GateThresholdDb
        double EqLowGainDb
        double EqMidGainDb
        double EqHighGainDb
        double LimiterThresholdDb
        bool IsAiGenerated
        string Description
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }

    ActivityLogs {
        int Id PK
        datetime Timestamp
        string ActionType
        string Description
        string Details
        int AudioTrackId FK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsActive
    }
```

### 4.2. Tablo Tanımları ve Kısıtlar (Constraints)
1. **`Categories` (Kategoriler Tablosu):** Ses dosyalarının mantıksal gruplarını tutar. `Name` sütunu benzersiz (unique) ve en fazla 50 karakterdir.
2. **`AudioTracks` (Ses Parçaları Tablosu):** Kütüphanedeki ses dosyalarının başlığını, disk yolunu, saniye cinsinden süresini, boyutunu, formatını ve toplam oynatılma sayısını (`PlayCount`) saklar. `CategoryId` yabancı anahtarı ile `Categories` tablosuna bağlıdır.
3. **`Tags` (Etiketler Tablosu):** Ses parçalarının akıllı aranmasını sağlayan normalize edilmiş etiketleri saklar. `Name` alanı benzersizdir ve küçük harfe zorlanır.
4. **`AudioTrackTags` (Çoka-Çok Bağlantı Tablosu):** `AudioTracks` ve `Tags` arasındaki çoka-çok (N:N) ilişkiyi sağlayan ara tablodur. `AudioTrackId` ve `TagId` birleşik birincil anahtardır (composite primary key).
5. **`SoundboardSlots` (Ses Tahtası Slotları Tablosu):** 3 favori slotun durumunu saklar (Android eşlikçi uygulamasındaki 3 buton ile eşleşir). `SlotNumber` alanı 1 ile 3 arasında ve benzersizdir. `AudioTrackId` yabancı anahtarı ile o slota atanmış ses parçasını gösterir (atanmamışsa `NULL`).
6. **`VoicePresets` (Mikrofon Ses Efekti Profilleri):** Pitch shift, gürültü kapısı eşiği, 3-bant EQ kazançları ve limiter eşiğini saklar. `IsAiGenerated` alanı profilin Gemini tarafından üretilip üretilmediğini belirtir.
7. **`ActivityLogs` (Olay Günlüğü Tablosu):** Ses çalma/durdurma olaylarını, CRUD işlemlerini ve AI sorgularını zaman damgasıyla kaydeder.

### 4.3. Silme Kuralları (Referential Integrity / Delete Behaviors)
Veri bütünlüğünü sağlamak adına Entity Framework Core Fluent API konfigürasyonlarında silme davranışları açıkça yapılandırılmıştır:
- **`Categories` -> `AudioTracks` (`OnDelete: Restrict`):** İçinde ses parçası bulunan bir kategori doğrudan silinemez. Veritabanı seviyesinde hata fırlatılır; böylece ses dosyalarının sahipsiz (yetim) kalması engellenir.
- **`AudioTracks` <-> `Tags` (`OnDelete: Cascade`):** Bir ses parçası veya bir etiket silindiğinde, `AudioTrackTags` ara tablosundaki ilişkili kayıtlar otomatik olarak temizlenir.
- **`AudioTracks` -> `SoundboardSlots` (`OnDelete: SetNull`):** Kütüphanedeki bir ses parçası silindiğinde, o parçanın yüklü olduğu slot satırı silinmez; yalnızca slotun `AudioTrackId` alanı `NULL` değerine çekilerek slot boşa çıkarılır. Bu sayede 3 favori slot mimarisi ve slot ayarları (kısayol, ses seviyesi, ducking, döngü) korunur. Uygulama açılışında `DbInitializer`, eski sürümlerden kalan 3'ten büyük veya geçersiz slot satırlarını otomatik olarak temizler (`ExecuteDeleteAsync`).
- **`AudioTracks` -> `ActivityLogs` (`OnDelete: SetNull`):** Ses parçası silinse dahi geçmiş oynatma istatistikleri ve denetim kayıtları korunur, logdaki referans `NULL` yapılır.

---

# 5. SINIF YAPISI VE MİMARİ (UML VE OOP İLKELERİ)

### 5.1. N-Katmanlı Mimari (N-Tier Architecture)
Proje, sorumlulukların net olarak ayrıldığı 4 ana katmandan ve 1 test projesinden oluşmaktadır:
- **`MicBridge.Core`:** Çekirdek katman. İş mantığından ve kullanıcı arayüzünden bağımsızdır; temel varlıkları (`Entities`), servis ve depo sözleşmelerini (`Interfaces`), veri aktarım nesnelerini (`Dtos`) ve özel hata sınıflarını (`Exceptions`) barındırır.
- **`MicBridge.DataAccess`:** Veri erişim katmanı. SQLite `AppDbContext`, EF Core Fluent API yapılandırmaları, veri tabanı göçleri (Migrations), generic `Repository<T>` ve özelleşmiş depoları içerir. `DbInitializer` ile ilk çalıştırmada tohumlama (seed) işlemlerini yapar.
- **`MicBridge.Business`:** İş mantığı katmanı. Veri doğrulama kuralları, `BaseService<T>` CRUD akışı, `NAudioEngine` mikser ve filtre zinciri yönetimi ile `GeminiAiService` yapay zeka istemcisini barındırır.
- **`MicBridge.UI`:** Kullanıcı arayüzü sunum katmanı. `DeckForm` ve `StudioForm` pencerelerini, `StudioPage` hiyerarşisindeki 6 yönetim sayfasını, DevExpress türevi özel kontrolleri (`StudioButton`, `StudioSlider`, `LevelMeter`, `StudioPanel`, `FavoritePad`, `WaveformStrip`), mat siyah temayı (`StudioTheme`), sistem tepsisi ve genel kısayol yönetimini (`StudioAppContext`, `HotkeyWindow`) içerir.
- **`MicBridge.Tests`:** xUnit birim ve entegrasyon testlerini içeren test katmanı (150 birim test).

### 5.2. UML Sınıf Diyagramı (Mermaid)

```mermaid
classDiagram
    direction TB

    %% ==========================================
    %% 1. VARLIK HİYERARŞİSİ (BaseEntity Hierarchy)
    %% ==========================================
    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsActive
        +GetSummary()* string
    }

    class Category {
        -string _name
        +string Name
        +string? Description
        +string? IconKey
        +ICollection~AudioTrack~ AudioTracks
        +GetSummary() string
    }

    class AudioTrack {
        -string _title
        -string _filePath
        -double _durationSeconds
        -long _fileSizeKb
        -int _playCount
        +string Title
        +string FilePath
        +double DurationSeconds
        +long FileSizeKb
        +AudioFormat Format
        +int CategoryId
        +Category? Category
        +ICollection~Tag~ Tags
        +ICollection~SoundboardSlot~ SoundboardSlots
        +int PlayCount
        +GetSummary() string
    }

    class Tag {
        -string _name
        +string Name
        +ICollection~AudioTrack~ AudioTracks
        +GetSummary() string
    }

    class SoundboardSlot {
        -int _slotNumber
        -string? _hotkeyChord
        -float _volume
        +int SlotNumber
        +int? AudioTrackId
        +AudioTrack? AudioTrack
        +string? HotkeyChord
        +float Volume
        +bool TriggersDucking
        +bool Loop
        +bool IsAssigned
        +GetSummary() string
    }

    class VoicePreset {
        -string _presetName
        -double _pitchShiftSemitones
        -double _gateThresholdDb
        -double _eqLowGainDb
        -double _eqMidGainDb
        -double _eqHighGainDb
        -double _limiterThresholdDb
        +string PresetName
        +double PitchShiftSemitones
        +double GateThresholdDb
        +double EqLowGainDb
        +double EqMidGainDb
        +double EqHighGainDb
        +double LimiterThresholdDb
        +bool IsAiGenerated
        +string? Description
        +GetSummary() string
    }

    class ActivityLog {
        -string _description
        +DateTime Timestamp
        +ActivityType ActionType
        +string Description
        +string? Details
        +int? AudioTrackId
        +AudioTrack? AudioTrack
        +GetSummary() string
    }

    BaseEntity <|-- Category
    BaseEntity <|-- AudioTrack
    BaseEntity <|-- Tag
    BaseEntity <|-- SoundboardSlot
    BaseEntity <|-- VoicePreset
    BaseEntity <|-- ActivityLog

    %% ==========================================
    %% 2. VERİ ERİŞİM KATMANI (Repositories)
    %% ==========================================
    class IRepository~T~ {
        <<interface>>
        +GetByIdAsync(int id) Task~T?~
        +GetAllAsync() Task~List~T~~
        +FindAsync(predicate) Task~List~T~~
        +AddAsync(T e) Task
        +Update(T e) void
        +DeleteAsync(int id) Task
        +SaveChangesAsync() Task~int~
    }

    class Repository~T~ {
        #AppDbContext Context
        #DbSet~T~ Set
        +GetByIdAsync(int id) Task~T?~
        +GetAllAsync() Task~List~T~~
        +FindAsync(predicate) Task~List~T~~
        +AddAsync(T e) Task
        +Update(T e) void
        +DeleteAsync(int id) Task
        +SaveChangesAsync() Task~int~
    }

    class IAudioTrackRepository {
        <<interface>>
        +GetAllWithDetailsAsync() Task~List~AudioTrack~~
        +GetByCategoryAsync(int categoryId) Task~List~AudioTrack~~
        +GetByIdWithDetailsAsync(int id) Task~AudioTrack?~
    }

    class ISoundboardSlotRepository {
        <<interface>>
        +GetAllWithTracksAsync() Task~List~SoundboardSlot~~
        +GetBySlotNumberAsync(int slotNumber) Task~SoundboardSlot?~
    }

    class ITagRepository {
        <<interface>>
        +GetOrCreateAsync(string name) Task~Tag~
    }

    class IActivityLogRepository {
        <<interface>>
        +GetRecentAsync(int count) Task~List~ActivityLog~~
        +GetPlayStatisticsAsync() Task~List~PlayStatistic~~
        +GetActionCountsAsync() Task~Dictionary~ActivityType_int~~
    }

    class CategoryRepository {
        +GetWithTrackCountsAsync() Task~List~CategoryWithCount~~
    }

    class AudioTrackRepository
    class SoundboardSlotRepository
    class TagRepository
    class ActivityLogRepository

    IRepository~T~ <|.. Repository~T~
    Repository~Category~ <|-- CategoryRepository
    Repository~AudioTrack~ <|-- AudioTrackRepository
    IAudioTrackRepository <|.. AudioTrackRepository
    Repository~SoundboardSlot~ <|-- SoundboardSlotRepository
    ISoundboardSlotRepository <|.. SoundboardSlotRepository
    Repository~Tag~ <|-- TagRepository
    ITagRepository <|.. TagRepository
    Repository~ActivityLog~ <|-- ActivityLogRepository
    IActivityLogRepository <|.. ActivityLogRepository

    %% ==========================================
    %% 3. İŞ SERVİSLERİ (Services)
    %% ==========================================
    class IService~T~ {
        <<interface>>
        +GetAllAsync() Task~List~T~~
        +GetByIdAsync(int id) Task~T?~
        +AddAsync(T entity) Task
        +UpdateAsync(T entity) Task
        +DeleteAsync(int id) Task
    }

    class BaseService~T~ {
        <<abstract>>
        #IRepository~T~ Repository
        #IActivityLogService ActivityLog
        #string EntityLabel*
        +GetAllAsync() Task~List~T~~
        +GetByIdAsync(int id) Task~T?~
        +AddAsync(T entity) Task
        +UpdateAsync(T entity) Task
        +DeleteAsync(int id) Task
        #ValidateAsync(T entity)* Task
        #BeforeDeleteAsync(T entity)* Task
    }

    class ICategoryService { <<interface>> }
    class IAudioTrackService { <<interface>> }
    class IVoicePresetService { <<interface>> }
    class ISoundboardService { <<interface>> }
    class IActivityLogService { <<interface>> }
    class IReportService { <<interface>> }

    class CategoryService
    class AudioTrackService
    class VoicePresetService
    class SoundboardService
    class ActivityLogService
    class ReportService

    IService~T~ <|.. BaseService~T~
    BaseService~Category~ <|-- CategoryService
    ICategoryService <|.. CategoryService
    BaseService~AudioTrack~ <|-- AudioTrackService
    IAudioTrackService <|.. AudioTrackService
    BaseService~VoicePreset~ <|-- VoicePresetService
    IVoicePresetService <|.. VoicePresetService
    ISoundboardService <|.. SoundboardService
    IActivityLogService <|.. ActivityLogService
    IReportService <|.. ReportService

    %% ==========================================
    %% 4. SES MOTORU & DSP ZİNCİRİ
    %% ==========================================
    class IAudioEngineService {
        <<interface>>
        +PlaySlot(int slotNumber) void
        +StopSlot(int slotNumber) void
        +StopAll() void
        +SetMasterVolume(float volume) void
        +GetInputMeter() float
        +GetOutputMeter() float
        +LoadSlot(SoundboardSlot slot) void
        +ApplyVoicePreset(VoicePreset? preset) void
        +PlayPreview(AudioTrack track) void
        +StopPreview() void
    }

    class NAudioEngine {
        -SwappableSampleProvider _microphoneInput
        -SwappableSampleProvider _voiceEffects
        -DuckingGainSampleProvider _microphoneGain
        -PeakMeterSampleProvider _inputMeter
        -MixingSampleProvider _mixer
        -RampedVolumeSampleProvider _master
        -PeakLimiterSampleProvider _limiter
        -PeakMeterSampleProvider _outputMeter
        -SlotVoicePlayer[] _voices
        +PlaySlot(int slotNumber) void
        +StopSlot(int slotNumber) void
        +StopAll() void
        +SetMasterVolume(float volume) void
    }

    class AudioPeakSummary {
        <<record>>
        +float[] Peaks
        +int SampleRate
        +Read(string path, int buckets)$ AudioPeakSummary
    }

    class HotkeyModifiers {
        <<enum>>
        None
        Alt
        Control
        Shift
        Win
    }

    class HotkeyChord {
        <<struct>>
        +HotkeyModifiers Modifiers
        +int VirtualKey
        +TryParse(string text, out HotkeyChord chord)$ bool
    }

    IAudioEngineService <|.. NAudioEngine
    HotkeyChord --> HotkeyModifiers
    NAudioEngine ..> AudioPeakSummary

    %% ==========================================
    %% 5. IAudioPlayer ÇOK BİÇİMLİLİK AİLESİ
    %% ==========================================
    class IAudioPlayer {
        <<interface>>
        +string Name
        +bool IsPlaying
        +Play() void
        +Stop() void
    }

    class SlotVoicePlayer {
        -float[] _data
        -int _position
        -int _state
        +int SlotNumber
        +float Volume
        +bool Loop
        +bool TriggersDucking
        +Play() void
        +Stop() void
    }

    class MicrophonePassthroughPlayer {
        -WasapiCapture _capture
        -BufferedWaveProvider _buffer
        -ISampleProvider _output
        +Play() void
        +Stop() void
    }

    IAudioPlayer <|.. SlotVoicePlayer
    IAudioPlayer <|.. MicrophonePassthroughPlayer
    NAudioEngine o-- IAudioPlayer : "mikrofon kaynağı"
    NAudioEngine *-- SlotVoicePlayer : "3 favori ve kütüphane oynatıcıları"

    %% ==========================================
    %% 6. YAPAY ZEKA SERVİSİ
    %% ==========================================
    class IAiAssistantService {
        <<interface>>
        +GenerateVoicePresetAsync(string prompt) Task~AiPresetSuggestion~
        +SuggestTagsAsync(string audioTitle, list) Task~AiTagSuggestion~
        +SearchSoundSemanticAsync(string query, list) Task~AiSearchResult~
    }

    class GeminiAiService {
        -HttpClient _http
        -GeminiOptions _options
        +GenerateVoicePresetAsync(string prompt) Task~AiPresetSuggestion~
        +SuggestTagsAsync(string audioTitle, list) Task~AiTagSuggestion~
        +SearchSoundSemanticAsync(string query, list) Task~AiSearchResult~
    }

    class GeminiOptions {
        +string ApiKey
        +string Model
        +string Endpoint
        +int TimeoutSeconds
        +bool HasUsableKey
        +Load(string path)$ GeminiOptions
    }

    IAiAssistantService <|.. GeminiAiService
    GeminiAiService --> GeminiOptions

    %% ==========================================
    %% 7. ÖZEL İSTİSNA HİYERARŞİSİ (Exceptions)
    %% ==========================================
    class Exception { <<system>> }

    class MicBridgeException {
        <<abstract>>
        +string UserMessage
    }

    class EntityValidationException {
        +string? PropertyName
    }

    class EntityNotFoundException {
        +string EntityName
        +object EntityId
    }

    class InvalidAudioVolumeException {
        +float Volume
    }

    class AudioFileNotFoundException {
        +string FilePath
    }

    class SlotAlreadyAssignedException {
        +int SlotNumber
    }

    class AiServiceUnavailableException

    class AudioDecodeException {
        +string FilePath
    }

    Exception <|-- MicBridgeException
    MicBridgeException <|-- EntityValidationException
    MicBridgeException <|-- EntityNotFoundException
    MicBridgeException <|-- InvalidAudioVolumeException
    MicBridgeException <|-- AudioFileNotFoundException
    MicBridgeException <|-- SlotAlreadyAssignedException
    MicBridgeException <|-- AiServiceUnavailableException
    MicBridgeException <|-- AudioDecodeException

    %% ==========================================
    %% 8. ARAYÜZ, FORMLAR, SAYFALAR VE ÖZEL KONTROLLER
    %% ==========================================
    class XtraForm { <<DevExpress>> }
    class XtraUserControl { <<DevExpress>> }
    class SimpleButton { <<DevExpress>> }
    class TrackBarControl { <<DevExpress>> }
    class ProgressBarControl { <<DevExpress>> }
    class PanelControl { <<DevExpress>> }
    class XtraReport { <<DevExpress>> }
    class NativeWindow { <<System>> }
    class ApplicationContext { <<System>> }

    class INotificationService {
        <<interface>>
        +ShowInfo(string message) void
        +ShowWarning(string message) void
        +ShowError(string message) void
    }

    class BaseStudioForm {
        -INotificationService _notifications
        #RunSafeAsync(Func~Task~ action) Task
        +ShowInfo(string message) void
        +ShowWarning(string message) void
        +ShowError(string message) void
    }

    class DeckForm {
        -StudioController _controller
        -FavoritePad[] _pads
        -TrackListControl _list
        -StudioSlider _micSlider
        -LevelMeter _micMeter
        +ShowDeck(bool activate) void
    }

    class StudioForm {
        -StudioController _controller
        -AccordionControl _mainNav
        -NavigationFrame _frame
        +ShowPage(StudioPageKind kind) void
    }

    class StudioPage {
        <<abstract>>
        #StudioController Controller
        #BaseStudioForm Host
        +OnActivated() void
        #RunSafeAsync(Func~Task~ action) Task
    }

    class LibraryPage {
        +OnActivated() void
    }
    class FavoritesPage {
        +OnActivated() void
    }
    class PresetsPage {
        +OnActivated() void
    }
    class AiPage {
        +OnActivated() void
    }
    class ReportsPage {
        +OnActivated() void
    }
    class SettingsPage {
        +OnActivated() void
    }

    class StudioButton {
        +StudioButtonKind Kind
        +string? IconName
        +string? Prefix
    }
    class StudioSlider {
        +double NormalizedValue
    }
    class LevelMeter {
        +float Level
        +float Peak
    }
    class StudioPanel {
        +string? Title
        +string? IconName
    }
    class FavoritePad {
        +int SlotNumber
        +Bind(SoundboardSlot? slot) void
    }
    class WaveformStrip {
        +SetSummary(AudioPeakSummary? summary) void
    }
    class TrackListControl {
        +SetTracks(IEnumerable~AudioTrack~ tracks) void
    }
    class TrackDetailPanel {
        +Bind(AudioTrack? track) void
    }
    class LibraryGridControl {
        +SetTracks(IEnumerable~AudioTrack~ tracks) void
    }

    class AiPresetPromptDialog
    class SemanticSearchDialog
    class CategoryManagementForm
    class AudioTrackEditForm
    class CategoryEditDialog
    class CategoryPickerDialog
    class SlotNumberDialog
    class SlotSettingsDialog
    class TagSuggestionDialog
    class TrackPickerDialog
    class VoicePresetEditDialog

    class StudioReportBase {
        <<abstract>>
        #CreateBandHeader() void
    }
    class LibraryInventoryReport
    class UsageStatisticsReport

    class StudioController {
        +AppServices Services
        +IAudioEngineService Engine
        +IReadOnlyList~AudioTrack~ Tracks
        +IReadOnlyList~VoicePreset~ Presets
        +PlaySlot(int slotNumber) Task
        +StopAll() Task
    }

    class StudioAppContext {
        -StudioController _controller
        -DeckForm _deck
        -StudioForm? _studio
        -HotkeyWindow _hotkeys
        -NotifyIcon _tray
    }

    class HotkeyWindow {
        +Register(int id, HotkeyChord chord) bool
    }

    class StudioTheme {
        <<static>>
        +Color Background
        +Color Surface
        +Color Accent
        +Apply()$ void
    }

    XtraForm <|-- BaseStudioForm
    INotificationService <|.. BaseStudioForm

    BaseStudioForm <|-- DeckForm
    BaseStudioForm <|-- StudioForm
    BaseStudioForm <|-- CategoryManagementForm
    BaseStudioForm <|-- AiPresetPromptDialog
    BaseStudioForm <|-- SemanticSearchDialog

    XtraForm <|-- AudioTrackEditForm
    XtraForm <|-- CategoryEditDialog
    XtraForm <|-- CategoryPickerDialog
    XtraForm <|-- SlotNumberDialog
    XtraForm <|-- SlotSettingsDialog
    XtraForm <|-- TagSuggestionDialog
    XtraForm <|-- TrackPickerDialog
    XtraForm <|-- VoicePresetEditDialog

    XtraUserControl <|-- StudioPage
    StudioPage <|-- LibraryPage
    StudioPage <|-- FavoritesPage
    StudioPage <|-- PresetsPage
    StudioPage <|-- AiPage
    StudioPage <|-- ReportsPage
    StudioPage <|-- SettingsPage

    SimpleButton <|-- StudioButton
    TrackBarControl <|-- StudioSlider
    ProgressBarControl <|-- LevelMeter
    PanelControl <|-- StudioPanel
    XtraUserControl <|-- FavoritePad
    XtraUserControl <|-- WaveformStrip
    XtraUserControl <|-- TrackListControl
    XtraUserControl <|-- TrackDetailPanel
    XtraUserControl <|-- LibraryGridControl

    XtraReport <|-- StudioReportBase
    StudioReportBase <|-- LibraryInventoryReport
    StudioReportBase <|-- UsageStatisticsReport

    ApplicationContext <|-- StudioAppContext
    NativeWindow <|-- HotkeyWindow

    StudioAppContext o-- DeckForm
    StudioAppContext o-- StudioController
    StudioAppContext o-- HotkeyWindow
    DeckForm o-- StudioController
    StudioForm o-- StudioController
    StudioForm o-- StudioPage
    StudioController o-- IAudioEngineService
    HotkeyWindow ..> HotkeyChord
```

### 5.3. Hangi OOP Kavramı Nerede? (Kod İncelemesi)

| OOP Kavramı | Projedeki Konumu (Dosya : Satır) | Somut Uygulanış Biçimi |
|---|---|---|
| **Sınıf (Class)** | `MicBridge.Core/Entities/AudioTrack.cs:9` | Durum (state) ve davranışları (behavior) kapsülleyen `AudioTrack` sınıfı; sistemdeki ses parçalarının veri modelini tanımlar. |
| **Nesne (Object)** | `MicBridge.Business/Services/AudioTrackService.cs:76-77` | Diskten yüklenen yeni bir ses için `new AudioTrack(...)` ifadesiyle bellek üzerinde somut bir nesne örneği (instance) oluşturulması. |
| **Kapsülleme (Encapsulation)** | `MicBridge.Core/Entities/SoundboardSlot.cs:15, 60-70` | `_volume` gizli (private) alanının `Volume` özelliği üzerinden kontrol edilmesi; 0.0 ile 1.0 aralığı dışındaki değerlerde `InvalidAudioVolumeException` fırlatılarak veri bütünlüğü korunur. |
| **Kapsülleme (Encapsulation)** | `MicBridge.Core/Entities/SoundboardSlot.cs:13, 20-30` | `_slotNumber` gizli alanının `SlotNumber` özelliği ile kontrol edilmesi; 1 ile 3 aralığı dışındaki değerlerde `EntityValidationException` fırlatılır. |
| **Kapsülleme (Encapsulation)** | `MicBridge.Core/Entities/Category.cs:10, 15-28` | `_name` private alanına erişimin `Name` property'si ile sınırlandırılması; boş değer kontrolü, `Trim()` işlemi ve 2-50 karakter sınırı kural dışı olduğunda `EntityValidationException` üretilir. |
| **Kapsülleme (Encapsulation)** | `MicBridge.Core/Entities/VoicePreset.cs:11, 40-49` | `_pitchShiftSemitones` alanının -12 ile +12 yarım ton sınırları arasında tutulmasını sağlayan kontrollü setter mekanizması. |
| **Kalıtım (Inheritance) — Varlık** | `MicBridge.Core/Entities/AudioTrack.cs:9` | `AudioTrack` sınıfının `BaseEntity` soyut sınıfından türeyerek `Id`, `CreatedAt`, `UpdatedAt`, `IsActive` alanlarını ve `GetSummary()` metodunu devralması. |
| **Kalıtım (Inheritance) — Servis** | `MicBridge.Business/Services/CategoryService.cs:7` | `CategoryService` sınıfının generic `BaseService<Category>` temel sınıfından türemesi ve ortak CRUD işleyişini devralması. |
| **Kalıtım (Inheritance) — Depo** | `MicBridge.DataAccess/Repositories/AudioTrackRepository.cs:7` | `AudioTrackRepository` sınıfının `Repository<AudioTrack>` generic deposundan türeyerek temel EF Core veri erişim metotlarını devralması. |
| **Kalıtım (Inheritance) — Form** | `MicBridge.UI/Forms/BaseStudioForm.cs:10`<br>`MicBridge.UI/Forms/DeckForm.cs:15`<br>`MicBridge.UI/Forms/StudioForm.cs:25` | `BaseStudioForm` sınıfının DevExpress `XtraForm` bileşeninden türemesi; `DeckForm` ve `StudioForm` pencerelerinin de `BaseStudioForm`'dan türeyerek hata yönetimi ve bildirim mekanizmalarını devralması. |
| **Kalıtım (Inheritance) — Sayfa** | `MicBridge.UI/Pages/StudioPage.cs:12`<br>`MicBridge.UI/Pages/LibraryPage.cs:16`<br>`MicBridge.UI/Pages/FavoritesPage.cs:14`<br>`MicBridge.UI/Pages/PresetsPage.cs:13` | Stüdyo yönetim sayfalarının (`LibraryPage`, `FavoritesPage`, `PresetsPage`, `AiPage`, `ReportsPage`, `SettingsPage`) DevExpress `XtraUserControl`'den türeyen soyut `StudioPage` temel sınıfından kalıtım alması. |
| **Kalıtım (Inheritance) — Kontrol** | `MicBridge.UI/Controls/StudioButton.cs:24`<br>`MicBridge.UI/Controls/StudioSlider.cs:11`<br>`MicBridge.UI/Controls/LevelMeter.cs:10`<br>`MicBridge.UI/Controls/StudioPanel.cs:11` | DevExpress temel kontrollerinden türetilen özel kontroller: `StudioButton : SimpleButton`, `StudioSlider : TrackBarControl`, `LevelMeter : ProgressBarControl`, `StudioPanel : PanelControl`, `FavoritePad : XtraUserControl`. |
| **Kalıtım (Inheritance) — Rapor** | `MicBridge.UI/Reports/LibraryInventoryReport.cs:10` | `LibraryInventoryReport`'un `StudioReportBase` sınıfından, onun da DevExpress `XtraReport` motorundan türemesi. |
| **Çok Biçimlilik (Polymorphism) — Sanal Metot** | `MicBridge.Core/Entities/BaseEntity.cs:20` | `GetSummary()` sanal (`virtual`) metot tanımı: Alt sınıfların kendi özet dizilerini üretmesi için varsayılan davranış tanımlar. |
| **Çok Biçimlilik (Polymorphism) — Metot Ezme** | `MicBridge.Core/Entities/AudioTrack.cs:135` | `AudioTrack` sınıfının `GetSummary()` metodunu ezerek (`override`) ses başlığı, süresi, formatı ve oynatma sayısını içeren özelleşmiş metin üretmesi. |
| **Çok Biçimlilik (Polymorphism) — Metot Ezme** | `MicBridge.Core/Entities/SoundboardSlot.cs:99-100` | `SoundboardSlot` sınıfının `GetSummary()` metodunu ezerek slot numarası, atanan ses adı ve yüzde ses seviyesini döndürmesi. |
| **Çok Biçimlilik (Polymorphism) — Çağrı Noktası** | `MicBridge.Business/Services/BaseService.cs:37, 46, 53` | `BaseService<T>` sınıfının somut varlık tipini bilmeden `entity.GetSummary()` çağrısı yapması ve polimorfik olarak üretilen metni olay günlüğüne kaydetmesi. |
| **Çok Biçimlilik (Polymorphism) — Sayfa Aktivasyonu** | `MicBridge.UI/Pages/StudioPage.cs:38`<br>`MicBridge.UI/Pages/LibraryPage.cs:78`<br>`MicBridge.UI/Pages/FavoritesPage.cs:38`<br>`MicBridge.UI/Forms/StudioForm.cs:75` | `StudioPage.OnActivated()` sanal metodunun alt sayfalar tarafından ezilmesi (`override`); `StudioForm.ShowPage` metodunda sayfa geçişinde `content.OnActivated()` çağrısının somut sayfa türünden bağımsız çok biçimli işletilmesi. |
| **Çok Biçimlilik (Polymorphism) — Arayüz** | `MicBridge.Core/Interfaces/IAudioPlayer.cs:7-13` | Farklı oynatıcı türleri için ortak arayüz sözleşmesi (`Play()`, `Stop()`, `IsPlaying`, `Name`). |
| **Çok Biçimlilik (Polymorphism) — Gerçekleme 1** | `MicBridge.Business/Audio/SlotVoicePlayer.cs:11` | `IAudioPlayer` arayüzünün soundboard slotları için gerçeklenmesi; RAM'deki ses verisini döngü ve sönümleme (fade-out) ile miksere aktarır. |
| **Çok Biçimlilik (Polymorphism) — Gerçekleme 2** | `MicBridge.Business/Audio/MicrophonePassthroughPlayer.cs:11` | `IAudioPlayer` arayüzünün canlı mikrofon için gerçeklenmesi; WASAPI donanım girişinden ses yakalayıp ortak stüdyo formatına dönüştürür. |
| **Çok Biçimlilik (Polymorphism) — Çalışma Zamanı** | `MicBridge.Business/Audio/NAudioEngine.cs:49, 171-176, 201, 238, 246` | `NAudioEngine` sınıfında ses oynatıcıların `IAudioPlayer` referansıyla tutulması; slot başlatırken (`player.Play()`), slot durdururken (`player.Stop()`) veya tümünü durdururken döngü içinde (`player.Stop()`) arayüz üzerinden çok biçimli olarak çağrılması. |
| **Arayüz (Interface) — Depo** | `MicBridge.Core/Interfaces/IRepository.cs:10` | `IRepository<T>` ile veri erişim katmanının CRUD işlemlerini ve asenkron sözleşmelerini tanımlar (`where T : BaseEntity`). |
| **Arayüz (Interface) — Servis** | `MicBridge.Core/Interfaces/IService.cs:9` | `IService<T>` ile iş katmanının temel varlık servis sözleşmesini tanımlar. |
| **Arayüz (Interface) — Ses Motoru** | `MicBridge.Core/Interfaces/IAudioEngineService.cs:9` | Masaüstü ses kartı mikseri, slot oynatma ve cihaz seçim işlemlerini soyutlayan `IDisposable` tabanlı arayüz. |
| **Arayüz (Interface) — Yapay Zeka** | `MicBridge.Core/Interfaces/IAiAssistantService.cs:8` | Google Gemini API ile preset üretimi, etiket önerisi ve anlamsal ses arama işlemlerini soyutlayan servis sözleşmesi. |
| **Arayüz (Interface) — Bildirim** | `MicBridge.Core/Interfaces/INotificationService.cs:6` | UI katmanına bağlı kalmadan servis veya form katmanından bilgi, uyarı ve hata bildirimlerini ileten arayüz. |
| **Soyut Sınıf (Abstract Class) — Domain** | `MicBridge.Core/Entities/BaseEntity.cs:7` | Tek başına örneği oluşturulamayan (`abstract`), tüm varlıkların kimlik ve zaman alanlarını toplayan temel sınıf. |
| **Soyut Sınıf (Abstract Class) — Servis** | `MicBridge.Business/Services/BaseService.cs:12` | Şablon Metot (Template Method) desenini uygulayan soyut temel servis; `protected abstract string EntityLabel { get; }` ve sanal doğrulama kancaları barındırır. |
| **Soyut Sınıf (Abstract Class) — Sayfa** | `MicBridge.UI/Pages/StudioPage.cs:12` | Stüdyo yönetim sayfalarının ortak başlık, alt başlık, asenkron işlem çalıştırma (`RunSafeAsync`) ve aktivasyon kancalarını toplayan soyut temel kontrol. |
| **Soyut Sınıf (Abstract Class) — İstisna** | `MicBridge.Core/Exceptions/MicBridgeException.cs:7` | Uygulamaya ait tüm özel hataların türediği ve Türkçe `UserMessage` taşıyan soyut temel istisna sınıfı. |
| **Soyut Sınıf (Abstract Class) — Rapor** | `MicBridge.UI/Reports/StudioReportBase.cs:13` | DevExpress XtraReport şablonlarının ortak başlık, logo, sayfa numarası ve yazı tiplerini belirleyen soyut rapor sınıfı. |
| **Generic Yapı (Generics) — Arayüz** | `MicBridge.Core/Interfaces/IRepository.cs:10` | `IRepository<T>`: Tip bağımsız generic veri erişim arayüzü. |
| **Generic Yapı (Generics) — Sınıf** | `MicBridge.DataAccess/Repositories/Repository.cs:12` | `Repository<T>`: Her varlık için tekrar kod yazmayı engelleyen generic EF Core veri erişim sınıfı. |
| **Generic Yapı (Generics) — Kısıt (Constraint)** | `MicBridge.Core/Interfaces/IRepository.cs:10` | `where T : BaseEntity`: Generic tip parametresinin mutlaka `BaseEntity` sınıfından türemesini zorunlu kılan tip güvenliği kuralı. |
| **Generic Yapı (Generics) — Metot** | `MicBridge.Core/Interfaces/IRepository.cs:14` | `Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)`: Generic tür üzerinde dinamik LINQ lambda ifadeleriyle filtreleme yapılması. |
| **Koleksiyon (Collection) — List** | `MicBridge.Core/Entities/Category.cs:35` | `public ICollection<AudioTrack> AudioTracks { get; set; } = new List<AudioTrack>();` (Kategoriye ait ses parçalarının tutulduğu generic liste). |
| **Koleksiyon (Collection) — List** | `MicBridge.Core/Entities/AudioTrack.cs:99` | `public ICollection<Tag> Tags { get; set; } = new List<Tag>();` (Parçaya atanan etiketlerin tutulduğu generic liste). |
| **Koleksiyon (Collection) — List** | `MicBridge.DataAccess/Repositories/Repository.cs:25` | `public virtual Task<List<T>> GetAllAsync() => Set.ToListAsync();` (Varlık kayıtlarının generic liste olarak döndürülmesi). |
| **Koleksiyon (Collection) — Dictionary** | `MicBridge.Business/Services/AudioTrackService.cs:13-19` | `Dictionary<string, AudioFormat> SupportedExtensions`: Dosya uzantılarını (`.wav`, `.mp3` vb.) ses formatı enum değerlerine eşleyen sabit anahtar-değer koleksiyonu. |
| **Koleksiyon (Collection) — Dictionary** | `MicBridge.Business/Services/SoundboardService.cs:14` | `private readonly Dictionary<int, SoundboardSlot> _cache`: Slot numarasına göre 3 favori slotun verilerini bellekte tutan hızlı erişim önbelleği. |
| **Koleksiyon (Collection) — Dictionary** | `MicBridge.DataAccess/Repositories/ActivityLogRepository.cs:36` | `rows.ToDictionary(r => r.Type, r => r.Count)`: Aktivite türlerine göre log sayılarını döndüren sözlük koleksiyonu. |
| **İstisna Yönetimi (Exception) — Temel** | `MicBridge.Core/Exceptions/MicBridgeException.cs:7` | `System.Exception`'dan türeyen ve kullanıcı dostu Türkçe hata mesajını kapsülleyen temel hata sınıfı. |
| **İstisna Yönetimi (Exception) — Özel Sınıf** | `MicBridge.Core/Exceptions/EntityValidationException.cs:6` | Varlık doğrulama kuralları (karakter sınırı, geçersiz format vb.) ihlal edildiğinde fırlatılan özel istisna. |
| **İstisna Yönetimi (Exception) — Özel Sınıf** | `MicBridge.Core/Exceptions/InvalidAudioVolumeException.cs:6` | Ses seviyesi 0.0 - 1.0 aralığının dışına çıktığında fırlatılan özel istisna sınıfı. |
| **İstisna Yönetimi (Exception) — Özel Sınıf** | `MicBridge.Core/Exceptions/AudioFileNotFoundException.cs:6` | İstenen ses dosyası diskte fiziksel olarak bulunamadığında fırlatılan istisna. |
| **İstisna Yönetimi (Exception) — Özel Sınıf** | `MicBridge.Core/Exceptions/AiServiceUnavailableException.cs:6` | Google Gemini API'ye erişilemediğinde, zaman aşımına uğradığında veya bozuk JSON döndüğünde fırlatılan istisna. |
| **İstisna Yönetimi (Exception) — Özel Sınıf** | `MicBridge.Business/Audio/AudioDecodeException.cs:8` | Ses dosyası diskte mevcut olduğu halde biçimi okunamadığında veya bozuk olduğunda fırlatılan istisna. |
| **İstisna Yönetimi (Exception) — Try-Catch** | `MicBridge.UI/Forms/BaseStudioForm.cs:26-45` | `RunSafeAsync` merkezi metodu: `try-catch` bloğu içinde `MicBridgeException` yakalayarak `ShowWarning(ex.UserMessage)` çağırır, beklenmeyen sistem hatalarında `ShowError(...)` açar ve `finally` bloğunda bekleme imlecini sıfırlar. |
| **İstisna Yönetimi (Exception) — Filtreli Catch** | `MicBridge.Business/Ai/GeminiOptions.cs:49-52` | `catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)`: Yalnızca beklenen I/O ve JSON hatalarını filtreleyerek güvenli varsayılan değerleri koruyan catch bloğu. |
| **Katmanlı Mimari (N-Tier Architecture)** | `MicBridge.Studio.sln` | Sistemin `MicBridge.Core`, `MicBridge.DataAccess`, `MicBridge.Business`, `MicBridge.UI` ve `MicBridge.Tests` olmak üzere sorumlulukları net ayrılmış 5 projeye bölünmesi. |

---

# 6. EKRAN GÖRÜNTÜLERİ VE KULLANICI ARAYÜZÜ

Arayüz tasarımında standart Windows Forms kontrolleri yerine tamamen DevExpress WinForms kontrolleri ve mat siyah stüdyo teması (`StudioTheme`) tercih edilmiştir.

### 6.1. Deck Penceresi & 3 Favori Slot
Ekranın sağ alt köşesinde, görev çubuğunun hemen üzerinde yer alan 380x600 boyutundaki Deck penceresi; oyun sırasında odağı almadan görüntülenebilen, 3 favori ses pedini, kütüphane hızlı oynatma listesini, VU seviye göstergelerini ve mikser kontrollerini içeren ana yüzdür.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/01-deck-penceresi.png]  
*Şekil 6.1: MicBridge Deck Penceresi, 3 Favori Pedi, Kütüphane Listesi ve Mikser Görünümü*

### 6.2. Stüdyo — Kütüphane Sayfası (GridControl & Dalga Formu)
Ses parçalarının listelendiği, filtrelendiği ve yönetildiği ekrandır. DevExpress `LibraryGridControl` üzerinde kategoriye göre gruplama, anlık arama paneli, oynatma sayacı ve alt panelde `WaveformStrip` ses dalga formu önizlemesi sunulur.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/02-kutuphane-sayfasi.png]  
*Şekil 6.2: Ses Kütüphanesi DevExpress GridControl Yönetimi ve Dalga Formu Ekranı*

### 6.3. Stüdyo — Favoriler Sayfası
Companion Android uygulamasındaki 3 buton ile eşleşen 3 favori slotun ayrıntılı yönetim sayfasıdır. Slotlara ses parçası atama, kaldırma, bireysel ses seviyesi (gain), ducking bayrağı ve döngüsel çalma (loop) ayarları yapılır.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/03-favoriler-sayfasi.png]  
*Şekil 6.3: 3 Favori Slot Yönetimi ve Ses Parametreleri Ekranı*

### 6.4. Stüdyo — Ses Efektleri (Presets) Sayfası
Mikrofon girişine uygulanan canlı DSP ses işleme profillerinin yönetildiği ekrandır. Gürültü kapısı (Noise Gate), 3-bant parametrik EQ (Low, Mid, High), perde kaydırma (Pitch Shift) ve tepe sınırlayıcı (Peak Limiter) parametreleri düzenlenir ve anlık olarak dinlenir.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/04-ses-efektleri-sayfasi.png]  
*Şekil 6.4: Mikrofon Canlı DSP Ses Efekti (Voice Preset) Yönetim Ekranı*

### 6.5. Stüdyo — AI Asistanı Sayfası
Google Gemini REST API entegrasyonu ile doğal dille ses efekti üretme, doğal dil tarifine göre kütüphanede anlamsal ses arama (semantic search) ve kütüphane parçalarına otomatik etiket önerme senaryolarının yönetildiği ekrandır.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/05-ai-asistani-sayfasi.png]  
*Şekil 6.5: Google Gemini Destekli Akıllı Asistan Ekranı*

### 6.6. Stüdyo — Raporlar Sayfası ve DevExpress XtraReport Önizleme
Kullanım istatistikleri ve kütüphane envanterinin görüntülendiği, yazdırılabildiği veya PDF olarak dışa aktarılabildiği DevExpress XtraReport baskı önizleme ekranıdır.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/06-raporlar-sayfasi.png]  
*Şekil 6.6: DevExpress XtraReport Rapor Önizleme Ekranı*

### 6.7. Stüdyo — Ayarlar Sayfası
Giriş mikrofonu aygıtı, çıkış stüdyo mikser aygıtı (sanal ses kablosu eşleşmesi) ve sistem çapı kısayolların (`RegisterHotKey`) kayıt durumlarının denetlendiği ayarlar ekranıdır.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/07-ayarlar-sayfasi.png]  
*Şekil 6.7: Ses Aygıtları ve Sistem Kısayol Tuşları Yapılandırma Ekranı*

---

# 7. KARŞILAŞILAN TEKNİK ZORLUKLAR VE ÇÖZÜMLERİ

Proje geliştirme sürecinde karşılaşılan temel teknik zorluklar ve kod düzeyinde üretilen çözümler şunlardır:

### 1. Oyun İçi Overlay ve Anti-Cheat (Anti-Hile) Tasarım Kararı
- **Zorluk:** Geleneksel oyun içi arayüzler (overlay) hedef oyun sürecine DLL enjeksiyonu yaparak veya doğrudan grafik API'lerine (DirectX/Vulkan SwapChain kancaları) kanca atarak çizim yapar. Ancak Easy Anti-Cheat, BattlEye ve Riot Vanguard gibi modern rekabetçi oyun anti-cheat sistemleri, belleğe dışarıdan enjekte edilen bilinmeyen modülleri ve kancaları kesin bir hile girişimi olarak değerlendirip oyunu kapatmakta veya oyuncu hesabını kalıcı olarak yasaklamaktadır (ban).
- **Çözüm:** Uygulama mimarisinde DLL enjeksiyonu veya grafik kancası kesin olarak reddedilmiş; Microsoft Xbox Game Bar yaklaşımı benimsenmiştir. `DeckForm` penceresi Win32 pencere bayraklarıyla (`WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST`) donatılmıştır. Bu sayede Deck, kenarlıksız pencere (borderless) veya modern tam ekran modunda çalışan oyunların üzerinde görünürken oyun penceresinin klavye ve fare odağını çalmaz; kullanıcı yalnızca pencereye tıkladığında (`WM_MOUSEACTIVATE`) etkileşime girer. Donanım düzeyinde gerçek özel tam ekran (exclusive fullscreen) modunda oyun yüzeyi pencereyi kapatsa dahi genel kısayol tuşları kesintisiz çalışmayı sürdürür.

### 2. Oyun Odaklıyken Sistem Çapı Genel Kısayollar (Global Hotkeys) ve Odak Kaybetmeme
- **Zorluk:** Kullanıcı oyun oynarken klavye girdileri doğrudan oyun penceresine yönlendirilir. Standart Windows Forms `KeyDown` olayları yalnızca ilgili form işletim sisteminde odaktayken çalışır. Formu zorla öne alıp odaklamak ise oyuncunun oyun kontrollerini kaybetmesine ve karakter hareketinin kesilmesine yol açar.
- **Çözüm:** Görünmez, yalnızca Windows mesajlarını dinleyen `HotkeyWindow : NativeWindow, IDisposable` sınıfı geliştirilmiştir. Windows API `RegisterHotKey` fonksiyonu ile `MOD_NOREPEAT` bayrağı kullanılarak `Ctrl+Shift+M` (Deck aç/kapat) ve `Ctrl+Alt+1..3` (favorileri çal/durdur) doğrudan işletim sistemi düzeyinde bu mesaj penceresine kaydedilmiştir. Kullanıcı oyun oynarken tuş kombinasyonuna bastığında Windows mesajı doğrudan `HotkeyWindow.WndProc` içerisindeki `WM_HOTKEY` mesajına düşer; oyunun odak durumu bozulmadan favori ses mikserde başlatılır veya Deck penceresi odak çalmadan (`ShowWithoutActivation`) görüntülenir.

### 3. Tek Örnek (Single Instance) Yönetimi ve Ses Aygıtı Çakışmalarını Önleme
- **Zorluk:** Kullanıcı uygulamanın zaten arka planda veya sistem tepsisinde çalıştığını fark etmeyip kısayoldan ya da başlat menüsünden uygulamayı yeniden başlattığında, ikinci bir NAudio ses motoru örneği aynı WASAPI donanım girişini veya sanal ses kablosunu açmaya çalışarak aygıt kilitleme hatalarına (`WasapiOut` / `WasapiCapture` COMException) yol açabilmektedir.
- **Çözüm:** `Program.cs` giriş noktasında işletim sistemi çapında adlandırılmış bir muteks (`Mutex(true, @"Local\MicBridgeStudio.SingleInstance", out bool firstInstance)`) kullanılmıştır. İkinci bir süreç başlatıldığında ilk örneğin çalıştığı anında tespit edilir; `NativeMethods.RegisterWindowMessage` ile tanımlanan özel `ShowDeckMessage` pencere mesajı çalışan ilk örneğin `HotkeyWindow` penceresine `PostMessage` ile iletilir ve ikinci süreç hemen sonlandırılır. Çalışan ilk örnek bu mesajı aldığında Deck penceresini sağ altta ekrana getirir.

### 4. DevExpress Varsayılan Temaları Üzerine Özel Mat Siyah (Matte Black) Tasarım
- **Zorluk:** DevExpress WinForms kontrolleri zengin ve karmaşık bir skinning motoruyla gelir; varsayılan temalar stüdyo ve yayıncı araçlarının ihtiyaç duyduğu modern, mat, minimalist koyu arayüz beklentisini karşılamamakta ve kontroller arasında görsel ton farkları oluşturmaktaydı.
- **Çözüm:** Merkezi `StudioTheme` sınıfı tanımlanarak tek bir renk belirteçleri kümesi (Background `#09090b`, Surface `#111114`, Accent `#10b981`, Danger `#ef4444` vb.) oluşturulmuştur. DevExpress "The Bezier" temel skin'i üzerine özel bir SVG paleti ("MicBridge Matte") çalışma zamanında enjekte edilmiş; `SimpleButton`, `TrackBarControl`, `ProgressBarControl`, `PanelControl` gibi kontrollerden türetilen özel stüdyo kontrolleri (`StudioButton`, `StudioSlider`, `LevelMeter`, `StudioPanel`, `FavoritePad`) ile arayüzde piksel hassasiyetinde tutarlı bir mat koyu tema elde edilmiştir.

### 5. Çok İş Parçacıklı (Multi-Threaded) Ses Grafiğinde Çakışma ve Tıklama (Click/Pop) Sorunları
- **Zorluk:** NAudio ses motoru yüksek öncelikli bir WASAPI rendering iş parçacığında çalışırken, slot oynatma/durdurma ve ses seviyesi değiştirme istekleri kullanıcı arayüzü (UI) iş parçacığından gelmektedir. Ses aniden kesildiğinde sinyal dalgasında sıfır geçişi (zero-crossing) sağlanamadığı için hoparlörde rahatsız edici tıklama/patlama (click/pop) sesleri oluşmaktaydı.
- **Çözüm:** `SlotVoicePlayer` ve `RampedVolumeSampleProvider` sınıflarında lineer ses sönümleme (10 milisaniyelik fade-out rampası) uygulanmıştır. Slot durdurulduğunda durum önce `Stopping` moduna alınır, 10 ms boyunca ses kademeli kısılarak sıfır seviyesine indirilir ve ancak o zaman mikserden çıkartılır. Slot durdurma ve hata olayları (`SlotStopped`, `EngineError`) ses iş parçacığı dışına güvenli biçimde delege edilmiştir.

### 6. Mikrofon Format Farklılıkları ve Yeniden Örnekleme (Resampling)
- **Zorluk:** Windows WASAPI mikrofon girişleri genellikle `WAVE_FORMAT_EXTENSIBLE` başlığıyla donanım tabanlı özel örnekleme hızlarında (örn: 44.1 kHz, 16-bit mono) ses üretir. Bu format NAudio'nun standart örnek dönüştürücülerine verildiğinde istisna fırlatmakta ve mikserin ortak stüdyo formatı (48 kHz, 32-bit float stereo) ile uyuşmamaktaydı.
- **Çözüm:** `MicrophonePassthroughPlayer` sınıfında `_capture.WaveFormat.AsStandardWaveFormat()` dönüşümü yapılmış, `BufferedWaveProvider` ile halka arabellek (ring buffer) kurulmuş ve `AudioFormats.ToShared()` adaptörü üzerinden `WdlResamplingSampleProvider` ile mikrofon sesi gerçek zamanlı olarak 48 kHz float stereo sinyale dönüştürülmüştür.

### 7. EF Core Çoka-Çok İlişkiler ve Referans Silme Kuralları (Delete Rules)
- **Zorluk:** `AudioTracks` ile `Tags` arasındaki çoka-çok ilişki silme işlemlerinde referans çakışmalarına yol açabiliyordu. Ayrıca bir ses parçası silindiğinde 3 slotluk sabit arayüz paneline sahip `SoundboardSlots` tablosundaki ilgili satırın tamamen silinmesi, arayüzdeki slot düzeninin bozulmasına ve indeks kaymalarına sebep olmaktaydı.
- **Çözüm:** Fluent API konfigürasyonlarında silme kuralları açıkça ayrıştırılmıştır: `AudioTrackTags` ara tablosu için `OnDelete(DeleteBehavior.Cascade)` tanımlanırken; `SoundboardSlots` ve `ActivityLogs` için `OnDelete(DeleteBehavior.SetNull)` kuralı atanmıştır. Ses silindiğinde slot kaydı korunmuş, yalnızca `AudioTrackId` alanı `NULL` yapılarak slot boşa çıkarılmıştır. Uygulama açılışında `DbInitializer` eski sürümlerden kalan 3'ten büyük slotları siler.

### 8. Google Gemini API'den Katı JSON Şeması Alınması
- **Zorluk:** Büyük Dil Modelleri (LLM) doğal dilde yanıt vermeye meyillidir. Serbest metin veya markdown etiketleri (````json ... ````) içeren yanıtlar, C# tarafında güçlü tipli DTO nesnelerine doğrudan dönüştürülemediğinde çalışma zamanı hatalarına yol açmaktaydı.
- **Çözüm:** Gemini REST API çağrısında `generationConfig` içerisine katı JSON şeması (`responseMimeType: "application/json"`, `responseSchema`) eklenmiştir. Parametrelerin izin verilen sayısal aralıkları (Pitch: -12..12, Gate: -90..0 dB, EQ: -18..18 dB) sistem talimatında kısıtlanmış ve gelen yanıt `System.Text.Json` ile doğrulanarak olası eksik alanlarda `AiServiceUnavailableException` fırlatılmıştır.

### 9. DevExpress 26.1 Deneme Sürümü ve Yerelleştirme Entegrasyonu
- **Zorluk:** DevExpress kurumsal bileşenleri standart WinForms kontrollerinden farklı bir lisanslama ve yerelleştirme mekanizmasına sahiptir. Deneme sürümü lisans anahtarının derleme ortamında tanınması ve kullanıcıya gösterilen varsayılan İngilizce butonların (OK, Cancel, Find) Türkçeleştirilmesi gerekmiştir.
- **Çözüm:** `%AppData%\DevExpress\DevExpress_License.txt` konfigürasyonu sağlanmış; `TurkishEditorsLocalizer` ve `TurkishGridLocalizer` sınıfları yazılarak mesaj kutusu ve tablo arama butonları ("Tamam", "İptal", "Bul", "Temizle") yerelleştirilmiştir.

---

# 8. SONUÇ, REPO BAĞLANTISI VE KAYNAKLAR

### 8.1. Sonuç ve Kazanımlar
Bu proje ile Nesne Yönelimli Programlama (OOP) ilkeleri (kapsülleme, kalıtım, çok biçimlilik, soyutlama), katmanlı yazılım mimarisi, ilişkisel veritabanı tasarımı (Code-First), gerçek zamanlı ses işleme ve yapay zeka API entegrasyonu başarıyla tek bir kurumsal masaüstü uygulamasında birleştirilmiştir.

3 favori slotlu Deck penceresi, tek tıkla çoklu ses çalma, AccordionControl gezinmeli Stüdyo yönetim merkezi, canlı mikrofon ducking ve ses filtreleri sistemi başarıyla sanal ses kablosuna yönlendirilmiş; 150 adet birim test ile projenin iş kuralları ve hata toleransı doğrulanmıştır.

Proje geliştirme sürecinde kod şablonlarının oluşturulması ve dokümantasyon aşamalarında yapay zeka destekli geliştirme araçlarından faydalanılmıştır.

### 8.2. Proje Kaynak Kodları (GitHub Repo)
- **Depo Bağlantısı:** [EKLENECEK: GitHub Repo Bağlantısı]
- **Proje Dizini:** `MicBridge.Studio`

### 8.3. Kaynakça
1. Microsoft .NET 8 ve C# 12 Resmi Dokümantasyonu (https://learn.microsoft.com/dotnet/)
2. Microsoft Entity Framework Core Belgeleri (https://learn.microsoft.com/ef/core/)
3. DevExpress WinForms Controls Documentation (https://docs.devexpress.com/WindowsForms/)
4. NAudio Audio Library GitHub Repository & Docs (https://github.com/naudio/NAudio)
5. Google Gemini API Reference Documentation (https://ai.google.dev/docs)
6. Gamma, E., Helm, R., Johnson, R., & Vlissides, J. (1994). *Design Patterns: Elements of Reusable Object-Oriented Software*. Addison-Wesley.
7. VB-Audio Virtual Apps — Virtual Audio Cable (https://vb-audio.com/Cable/)

---

### [EKLENECEK: Kişisel Notlar ve Ek Açıklamalar]
*(Öğrenci bu alana projeyi hazırlarken edindiği kişisel deneyimleri veya sunum için eklemek istediği özel notları yazabilir.)*
