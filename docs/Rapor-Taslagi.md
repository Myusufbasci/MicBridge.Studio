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
Canlı yayıncılar, içerik üreticileri, podcast yayıncıları ve çevrimiçi toplantı katılımcıları (Discord, OBS, Zoom, Teams vb.); yayın veya görüşme esnasında dinleyicilere anlık ses efektleri (soundboard jingle, reaksiyon sesi) dinletmek ve mikrofon ses kalitesini anlık filtrelerle (gürültü kapısı, ekolayzer, perde kaydırma, limiter) iyileştirmek istemektedir. Ancak geleneksel yazılımlar ya yüksek lisans ücretlerine tabidir ya da karmaşık, kullanıcı dostu olmayan arayüzlere sahiptir.

**MicBridge Studio**, modern masaüstü yazılım geliştirme standartlarına uygun olarak tasarlanmış; Windows üzerinde sanal ses kablosu (Virtual Audio Cable) aracılığıyla mikrofon girişini ve 32 slotlu ses tahtasını tek bir profesyonel stüdyo mikserinde birleştiren akıllı bir ses kartı ve otomasyon sistemidir.

Projenin temel hedefleri şunlardır:
1. **Düşük Gecikmeli Ses Karıştırma ve Sanal Yönlendirme:** NAudio ve Windows WASAPI altyapısını kullanarak canlı mikrofon sesi ile diskteki ses efektlerini sıfır çakışmayla mikslemek ve üçüncü parti uygulamaların mikrofon olarak algılayabileceği sanal ses aygıtına ("CABLE Input") kesintisiz aktarmak.
2. **Akıllı Mikrofon Ducking Desteği:** Bir soundboard efekti tetiklendiğinde mikrofondan gelen sesin seviyesini otomatik olarak kısarak (ducking) sesteki bozulmaları ve karmaşayı önlemek.
3. **Kapsamlı Veri Yönetimi (CRUD & Raporlama):** SQLite ve Entity Framework Core Code-First kullanarak ses dosyalarını, kategorileri, etiketleri ve kullanım loglarını ilişkisel bir veritabanında saklamak; DevExpress GridControl ve XtraReport ile profesyonel raporlar üretmek.
4. **Yapay Zeka (AI) Destekli Akıllı Asistan:** Google Gemini REST API entegrasyonu ile doğal dille tarif edilen ses efekt parametrelerini (preset) otomatik üretmek, ses dosyalarına akıllı etiketler önermek ve doğal dil sorgularıyla kütüphanede anlamsal ses araması (semantic search) gerçekleştirmek.
5. **Nesne Yönelimli Programlama (OOP) Prensiplerine Tam Uyum:** Kapsülleme (encapsulation), kalıtım (inheritance), çok biçimlilik (polymorphism), arayüzler (interfaces), generic yapılar ve özel hata sınıflarıyla akademik düzeyde temiz bir N-Katmanlı mimari sunmak.

### 2.2. Projenin Kapsamı
- 8x4 düzeninde 32 slotluk buton matrisi ile anında ses çalma, durdurma, ses düzeyi ve döngü kontrolü.
- WAV, MP3 ve FLAC formatlarındaki seslerin kütüphaneye aktarımı ve kategorizasyonu.
- Gerçek zamanlı ses filtreleri: Noise Gate (gürültü engelleme), 3-Bant Parametrik EQ, Pitch Shift (perde değiştirme), Peak Limiter ve tepe göstergesi (VU metreler).
- Kullanım istatistikleri ve envanter dökümünün DevExpress XtraReport ile PDF'e aktarılması.

---

# 3. KULLANILAN TEKNOLOJİLER

Projede endüstri standardı modern kütüphaneler ve kesin sürüm numaraları kullanılmıştır:

| Kategori | Teknoloji / Kütüphane | Sürüm | Kullanım Amacı ve Gerekçesi |
|---|---|---|---|
| **Programlama Dili** | C# | 12.0 | Tip güvenliği, kayıt sınıfları (record), desen eşleme (pattern matching), modern dil yetenekleri. |
| **Çalışma Zamanı** | .NET | 8.0 (`net8.0-windows`) | Yüksek performanslı LTS (Long Term Support) masaüstü çalışma platformu. |
| **Kullanıcı Arayüzü** | DevExpress WinForms | 26.1.6 | Endüstri standardı kurumsal bileşen seti: RibbonControl, GridControl, TileControl, XtraReport, XtraMessageBox. |
| **Veritabanı Motoru** | SQLite | 3.x | Dosya tabanlı, sunucusuz, taşınabilir ve yerel ilişkisel veritabanı. |
| **ORM Çatısı** | Entity Framework Core | 8.0.33 | Code-First mimarisi, Fluent API ilişki ve kaskad kuralları, otomatik veritabanı göçleri (Migrations). |
| **Ses İşleme Motoru** | NAudio | 2.2.1 | Windows WASAPI donanım yakalama/yürütme, 32-bit float mikser, ses filtreleri ve format dönüştürme. |
| **Yapay Zeka API** | Google Gemini REST API | `gemini-2.5-flash` | `HttpClient` ve `System.Text.Json` ile JSON şeması doğrulamalı akıllı preset, etiket ve anlamsal arama. |
| **Birim Test Çatısı** | xUnit | 2.9.3 | Katmanların, iş servislerinin, ses grafiğinin ve doğrulama kurallarının test edilmesi (126 test). |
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
5. **`SoundboardSlots` (Ses Tahtası Slotları Tablosu):** 32 slotun durumunu saklar. `SlotNumber` alanı 1 ile 32 arasında ve benzersizdir. `AudioTrackId` yabancı anahtarı ile o slota atanmış ses parçasını gösterir (atanmamışsa `NULL`).
6. **`VoicePresets` (Mikrofon Ses Efekti Profilleri):** Pitch shift, gürültü kapısı eşiği, 3-bant EQ kazançları ve limiter eşiğini saklar. `IsAiGenerated` alanı profilin Gemini tarafından üretilip üretilmediğini belirtir.
7. **`ActivityLogs` (Olay Günlüğü Tablosu):** Ses çalma/durdurma olaylarını, CRUD işlemlerini ve AI sorgularını zaman damgasıyla kaydeder.

### 4.3. Silme Kuralları (Referential Integrity / Delete Behaviors)
Veri bütünlüğünü sağlamak adına Entity Framework Core Fluent API konfigürasyonlarında silme davranışları açıkça yapılandırılmıştır:
- **`Categories` -> `AudioTracks` (`OnDelete: Restrict`):** İçinde ses parçası bulunan bir kategori doğrudan silinemez. Veritabanı seviyesinde hata fırlatılır; böylece ses dosyalarının sahipsiz (yetim) kalması engellenir.
- **`AudioTracks` <-> `Tags` (`OnDelete: Cascade`):** Bir ses parçası veya bir etiket silindiğinde, `AudioTrackTags` ara tablosundaki ilişkili kayıtlar otomatik olarak temizlenir.
- **`AudioTracks` -> `SoundboardSlots` (`OnDelete: SetNull`):** Kütüphanedeki bir ses parçası silindiğinde, o parçanın yüklü olduğu slot satırı silinmez; yalnızca slotun `AudioTrackId` alanı `NULL` değerine çekilerek slot boşa çıkarılır. Bu sayede 32 slotluk sabit arayüz düzeni korunur.
- **`AudioTracks` -> `ActivityLogs` (`OnDelete: SetNull`):** Ses parçası silinse dahi geçmiş oynatma istatistikleri ve denetim kayıtları korunur, logdaki referans `NULL` yapılır.

---

# 5. SINIF YAPISI VE MİMARİ (UML VE OOP İLKELERİ)

### 5.1. N-Katmanlı Mimari (N-Tier Architecture)
Proje, sorumlulukların net olarak ayrıldığı 4 ana katmandan ve 1 test projesinden oluşmaktadır:
- **`MicBridge.Core`:** Çekirdek katman. İş mantığından ve kullanıcı arayüzünden bağımsızdır; temel varlıkları (`Entities`), servis ve depo sözleşmelerini (`Interfaces`), veri aktarım nesnelerini (`Dtos`) ve özel hata sınıflarını (`Exceptions`) barındırır.
- **`MicBridge.DataAccess`:** Veri erişim katmanı. SQLite `AppDbContext`, EF Core Fluent API yapılandırmaları, veri tabanı göçleri (Migrations), generic `Repository<T>` ve özelleşmiş depoları içerir. `DbInitializer` ile ilk çalıştırmada tohumlama (seed) işlemlerini yapar.
- **`MicBridge.Business`:** İş mantığı katmanı. Veri doğrulama kuralları, `BaseService<T>` CRUD akışı, `NAudioEngine` mikser ve filtre zinciri yönetimi ile `GeminiAiService` yapay zeka istemcisini barındırır.
- **`MicBridge.UI`:** Kullanıcı arayüzü sunum katmanı. DevExpress `RibbonForm`, `XtraForm`, `GridControl`, `TileControl`, `XtraReport` bileşenlerini ve form mantığını içerir.
- **`MicBridge.Tests`:** xUnit birim ve entegrasyon testlerini içeren test katmanı.

### 5.2. UML Sınıf Diyagramı (Mermaid)

```mermaid
classDiagram
    direction TB

    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsActive
        +GetSummary()* string
    }

    class AudioTrack {
        -string _title
        -string _filePath
        -double _durationSeconds
        -long _fileSizeKb
        +string Title
        +string FilePath
        +double DurationSeconds
        +AudioFormat Format
        +int CategoryId
        +GetSummary() string
    }

    class IRepository~T~ {
        <<interface>>
        +GetByIdAsync(int id) Task~T?~
        +GetAllAsync() Task~List~T~~
        +AddAsync(T e) Task
        +Update(T e) void
        +DeleteAsync(int id) Task
    }

    class Repository~T~ {
        #AppDbContext Context
        #DbSet~T~ Set
        +GetByIdAsync(int id) Task~T?~
        +GetAllAsync() Task~List~T~~
        +AddAsync(T e) Task
        +Update(T e) void
        +DeleteAsync(int id) Task
    }

    class BaseService~T~ {
        <<abstract>>
        #IRepository~T~ Repository
        #IActivityLogService ActivityLog
        #string EntityLabel*
        +GetAllAsync() Task~List~T~~
        +AddAsync(T entity) Task
        +UpdateAsync(T entity) Task
        +DeleteAsync(int id) Task
        #ValidateAsync(T entity)* Task
        #BeforeDeleteAsync(T entity)* Task
    }

    class IAudioPlayer {
        <<interface>>
        +string Name
        +bool IsPlaying
        +Play() void
        +Stop() void
    }

    class SlotVoicePlayer {
        +int SlotNumber
        +float Volume
        +Play() void
        +Stop() void
    }

    class MicrophonePassthroughPlayer {
        +Play() void
        +Stop() void
    }

    class IAudioEngineService {
        <<interface>>
        +PlaySlot(int slotNumber) void
        +StopSlot(int slotNumber) void
        +StopAll() void
    }

    class NAudioEngine {
        -SlotVoicePlayer[] _voices
        -IAudioPlayer _microphone
        +PlaySlot(int slotNumber) void
        +StopSlot(int slotNumber) void
    }

    class IAiAssistantService {
        <<interface>>
        +GenerateVoicePresetAsync(string prompt) Task~AiPresetSuggestion~
    }

    class GeminiAiService {
        -HttpClient _http
        +GenerateVoicePresetAsync(string prompt) Task~AiPresetSuggestion~
    }

    class MicBridgeException {
        <<abstract>>
        +string UserMessage
    }

    class BaseStudioForm {
        #RunSafeAsync(Func~Task~ action) Task
    }

    BaseEntity <|-- AudioTrack
    IRepository~T~ <|.. Repository~T~
    BaseService~T~ o-- IRepository~T~
    IAudioPlayer <|.. SlotVoicePlayer
    IAudioPlayer <|.. MicrophonePassthroughPlayer
    IAudioEngineService <|.. NAudioEngine
    NAudioEngine o-- IAudioPlayer
    IAiAssistantService <|.. GeminiAiService
    Exception <|-- MicBridgeException
    RibbonForm <|-- BaseStudioForm
```

### 5.3. Hangi OOP Kavramı Nerede? (Kod İncelemesi)

| OOP Kavramı | Projedeki Konumu (Dosya : Satır) | Somut Uygulanış Biçimi |
|---|---|---|
| **Sınıf ve Nesne (Class & Object)** | `MicBridge.Core/Entities/AudioTrack.cs:9`<br>`MicBridge.Business/Services/AudioTrackService.cs:76-78` | `AudioTrack` sınıfı ses dosyalarının durum ve davranışlarını tanımlar. Servis katmanında `new AudioTrack(...)` ifadesiyle somut nesneler üretilir. |
| **Kapsülleme (Encapsulation)** | `MicBridge.Core/Entities/SoundboardSlot.cs:13, 57-67`<br>`MicBridge.Core/Entities/Category.cs:10, 15-28` | Gizli (`private`) alanlar kontrollü `get/set` özellikleri ile korunur. Slot ses seviyesinde `[0.0, 1.0]` aralığı dışı için `InvalidAudioVolumeException`, kategori adında boşluk veya uzunluk ihlali için `EntityValidationException` fırlatılır. |
| **Kalıtım (Inheritance)** | `MicBridge.Core/Entities/AudioTrack.cs:9`<br>`MicBridge.Business/Services/CategoryService.cs:7`<br>`MicBridge.UI/Forms/MainStudioRibbonForm.cs:18` | `AudioTrack : BaseEntity` kalıtımı ortak alanları devralır. `CategoryService : BaseService<Category>` ortak CRUD mantığını, `MainStudioRibbonForm : BaseStudioForm` ise pencere hata yönetimini devralır. |
| **Çok Biçimlilik (Polymorphism) — Sanal Metot** | `MicBridge.Core/Entities/BaseEntity.cs:20`<br>`MicBridge.Core/Entities/AudioTrack.cs:135`<br>`MicBridge.Business/Services/BaseService.cs:37` | `BaseEntity.GetSummary()` sanal metodu, `AudioTrack` ve diğer varlıklar tarafından `override` edilmiştir. `BaseService<T>` somut varlık türünü bilmeden `entity.GetSummary()` çağırarak polimorfik log kaydı oluşturur. |
| **Çok Biçimlilik (Polymorphism) — Arayüz** | `MicBridge.Core/Interfaces/IAudioPlayer.cs:7-13`<br>`MicBridge.Business/Audio/SlotVoicePlayer.cs:11`<br>`MicBridge.Business/Audio/MicrophonePassthroughPlayer.cs:11`<br>`MicBridge.Business/Audio/NAudioEngine.cs:154-159, 185, 193` | `SlotVoicePlayer` (RAM'deki sesi çalan) ve `MicrophonePassthroughPlayer` (donanım mikrofonunu yakalayan) sınıfları aynı `IAudioPlayer` arayüzünü uygular. `NAudioEngine` ses motoru, ses oynatıcılarını `IAudioPlayer` referansıyla tutar ve `Play()` / `Stop()` çağrılarını polimorfik olarak yürütür. |
| **Arayüzler (Interfaces)** | `MicBridge.Core/Interfaces/IRepository.cs:10`<br>`MicBridge.Core/Interfaces/IAudioEngineService.cs:9`<br>`MicBridge.Core/Interfaces/IAiAssistantService.cs:8` | Katmanlar arası gevşek bağlılığı (loose coupling) sağlamak amacıyla veri erişimi, ses motoru ve yapay zeka operasyonları arayüzlerle soyutlanmıştır. |
| **Soyut Sınıflar (Abstract Classes)** | `MicBridge.Core/Entities/BaseEntity.cs:7`<br>`MicBridge.Business/Services/BaseService.cs:12`<br>`MicBridge.Core/Exceptions/MicBridgeException.cs:7` | Tek başına üretilemeyen; `BaseService<T>` örneğinde Şablon Metot desenini (Template Method Pattern) barındıran temel sınıflardır. |
| **Generic Yapılar (Generics)** | `MicBridge.Core/Interfaces/IRepository.cs:10`<br>`MicBridge.DataAccess/Repositories/Repository.cs:12` | `IRepository<T> where T : BaseEntity` ve `Repository<T>` generic yapıları sayesinde her varlık için ayrı CRUD kodları yazılmadan tip güvenli veri erişimi sağlanmıştır. |
| **Koleksiyonlar (List & Dictionary)** | `MicBridge.Core/Entities/Category.cs:35`<br>`MicBridge.Business/Services/AudioTrackService.cs:13-19`<br>`MicBridge.Business/Services/SoundboardService.cs:14` | Varlık ilişkilerinde `List<AudioTrack>` kullanılır. Dosya uzantı-format eşleşmesinde ve 32 slotluk önbellek yönetiminde `Dictionary<K, V>` koleksiyonundan faydalanılmıştır. |
| **İstisna Yönetimi (Exception Handling)** | `MicBridge.Core/Exceptions/MicBridgeException.cs:7`<br>`MicBridge.UI/Forms/BaseStudioForm.cs:22-41` | `MicBridgeException` temelindeki 7 adet özel hata sınıfı Türkçe kullanıcı mesajı taşır. UI katmanındaki `RunSafeAsync` metodu merkezi try-catch ile hataları yakalayıp kullanıcı dostu DevExpress uyarı kutusuna dönüştürür. |

---

# 6. EKRAN GÖRÜNTÜLERİ VE KULLANICI ARAYÜZÜ

Arayüz tasarımında standart Windows Forms kontrolleri yerine tamamen DevExpress WinForms kontrolleri tercih edilmiştir.

### 6.1. Ana Form & 32 Slot Soundboard Matrisi
Ana stüdyo ekranında DevExpress `RibbonControl` üst menüsü ve `SoundboardPanelControl` 32 slotluk buton ızgarası yer alır. Her buton slot numarasını, parça başlığını, klavye kısayolunu ve oynatma durumunu görüntüler.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/01-ana-pencere-soundboard.png]  
*Şekil 6.1: MicBridge Studio Ana Ekranı, DevExpress Ribbon Menü ve 32 Slot Soundboard Görünümü*

### 6.2. Kütüphane GridControl & Arama / Filtreleme
Ses parçalarının listelendiği ekranda DevExpress `GridControl` ve `GridView` kullanılmıştır. Kategoriye göre gruplama, anlık canlı arama kutusu (Find Panel), sütun sıralama ve Excel'e dışa aktarma yetenekleri bulunur.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/02-kutuphane-grid.png]  
*Şekil 6.2: Ses Kütüphanesi DevExpress GridControl Yönetim Ekranı*

### 6.3. Gemini AI Akıllı Preset Üretim Penceresi
Kullanıcının doğal dil isteği girdiği ve üretilen EQ/Pitch parametrelerini önizleyip sisteme uyguladığı formdur.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/03-ai-preset-dialog.png]  
*Şekil 6.3: Google Gemini API Destekli Akıllı Ses Efekti (Voice Preset) Üretim Diyaloğu*

### 6.4. Doğal Dil ile Anlamsal Ses Arama (Semantic Search)
Kullanıcının tarifine göre yapay zekanın kütüphanedeki ses başlıklarını ve etiketlerini değerlendirerek en uygun parçayı bulduğu arama ekranıdır.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/04-ai-semantic-search.png]  
*Şekil 6.4: Doğal Dil ile Anlamsal Ses Arama Ekranı*

### 6.5. DevExpress XtraReport Rapor Önizleme
Kullanım istatistikleri ve kütüphane envanterinin görüntülendiği, yazdırılabildiği veya PDF olarak kaydedilebildiği rapor önizleme penceresidir.

[EKLENECEK: Ekran Görüntüsü - docs/screenshots/05-rapor-onizleme.png]  
*Şekil 6.5: DevExpress XtraReport Kullanım İstatistiği ve Rapor Önizleme Ekranı*

---

# 7. KARŞILAŞILAN TEKNİK ZORLUKLAR VE ÇÖZÜMLERİ

Proje geliştirme sürecinde karşılaşılan 5 temel teknik zorluk ve kod düzeyinde üretilen çözümler şunlardır:

### 1. Çok İş Parçacıklı (Multi-Threaded) Ses Grafiğinde Çakışma ve Tıklama (Click/Pop) Sorunları
- **Zorluk:** NAudio ses motoru yüksek öncelikli bir WASAPI rendering iş parçacığında çalışırken, slot oynatma/durdurma ve ses seviyesi değiştirme istekleri kullanıcı arayüzü (UI) iş parçacığından gelmektedir. Ses aniden kesildiğinde sinyal dalgasında sıfır geçişi (zero-crossing) sağlanamadığı için hoparlörde rahatsız edici tıklama/patlama (click/pop) sesleri oluşmaktaydı.
- **Çözüm:** `SlotVoicePlayer` ve `RampedVolumeSampleProvider` sınıflarında lineer ses sönümleme (10 milisaniyelik fade-out rampası) uygulanmıştır. Slot durdurulduğunda durum önce `Stopping` moduna alınır, 10 ms boyunca ses kademeli kısılarak sıfır seviyesine indirilir ve ancak o zaman mikserden çıkartılır. Slot durdurma ve hata olayları (`SlotStopped`, `EngineError`) ses iş parçacığı dışına güvenli biçimde delege edilmiştir.

### 2. Mikrofon Format Farklılıkları ve Yeniden Örnekleme (Resampling)
- **Zorluk:** Windows WASAPI mikrofon girişleri genellikle `WAVE_FORMAT_EXTENSIBLE` başlığıyla donanım tabanlı özel örnekleme hızlarında (örn: 44.1 kHz, 16-bit mono) ses üretir. Bu format NAudio'nun standart örnek dönüştürücülerine verildiğinde istisna fırlatmakta ve mikserin ortak stüdyo formatı (48 kHz, 32-bit float stereo) ile uyuşmamaktaydı.
- **Çözüm:** `MicrophonePassthroughPlayer` sınıfında `_capture.WaveFormat.AsStandardWaveFormat()` dönüşümü yapılmış, `BufferedWaveProvider` ile halka arabellek (ring buffer) kurulmuş ve `AudioFormats.ToShared()` adaptörü üzerinden `WdlResamplingSampleProvider` ile mikrofon sesi gerçek zamanlı olarak 48 kHz float stereo sinyale dönüştürülmüştür.

### 3. EF Core Çoka-Çok İlişkiler ve Referans Silme Kuralları (Delete Rules)
- **Zorluk:** `AudioTracks` ile `Tags` arasındaki çoka-çok ilişki silme işlemlerinde referans çakışmalarına yol açabiliyordu. Ayrıca bir ses parçası silindiğinde 32 slotluk sabit arayüz paneline sahip `SoundboardSlots` tablosundaki ilgili satırın tamamen silinmesi, arayüzdeki slot düzeninin bozulmasına ve indeks kaymalarına sebep olmaktaydı.
- **Çözüm:** Fluent API konfigürasyonlarında silme kuralları açıkça ayrıştırılmıştır: `AudioTrackTags` ara tablosu için `OnDelete(DeleteBehavior.Cascade)` tanımlanırken; `SoundboardSlots` ve `ActivityLogs` için `OnDelete(DeleteBehavior.SetNull)` kuralı atanmıştır. Ses silindiğinde slot kaydı korunmuş, yalnızca `AudioTrackId` alanı `NULL` yapılarak slot boşa çıkarılmıştır.

### 4. Google Gemini API'den Katı JSON Şeması Alınması
- **Zorluk:** Büyük Dil Modelleri (LLM) doğal dilde yanıt vermeye meyillidir. Serbest metin veya markdown etiketleri (````json ... ````) içeren yanıtlar, C# tarafında güçlü tipli DTO nesnelerine doğrudan dönüştürülemediğinde çalışma zamanı hatalarına yol açmaktaydı.
- **Çözüm:** Gemini REST API çağrısında `generationConfig` içerisine katı JSON şeması (`responseMimeType: "application/json"`, `responseSchema`) eklenmiştir. Parametrelerin izin verilen sayısal aralıkları (Pitch: -12..12, Gate: -90..0 dB, EQ: -18..18 dB) sistem talimatında kısıtlanmış ve gelen yanıt `System.Text.Json` ile doğrulanarak olası eksik alanlarda `AiServiceUnavailableException` fırlatılmıştır.

### 5. DevExpress 26.1 Deneme Sürümü ve Yerelleştirme Entegrasyonu
- **Zorluk:** DevExpress kurumsal bileşenleri standart WinForms kontrollerinden farklı bir lisanslama ve yerelleştirme mekanizmasına sahiptir. Deneme sürümü lisans anahtarının derleme ortamında tanınması ve kullanıcıya gösterilen varsayılan İngilizce butonların (OK, Cancel, Find) Türkçeleştirilmesi gerekmiştir.
- **Çözüm:** `%AppData%\DevExpress\DevExpress_License.txt` konfigürasyonu sağlanmış; `TurkishEditorsLocalizer` ve `TurkishGridLocalizer` sınıfları yazılarak mesaj kutusu ve tablo arama butonları ("Tamam", "İptal", "Bul", "Temizle") yerelleştirilmiştir.

---

# 8. SONUÇ, REPO BAĞLANTISI VE KAYNAKLAR

### 8.1. Sonuç ve Kazanımlar
Bu proje ile Nesne Yönelimli Programlama (OOP) ilkeleri (kapsülleme, kalıtım, çok biçimlilik, soyutlama), katmanlı yazılım mimarisi, ilişkisel veritabanı tasarımı (Code-First), gerçek zamanlı ses işleme ve yapay zeka API entegrasyonu başarıyla tek bir kurumsal masaüstü uygulamasında birleştirilmiştir. 

32 slotlu ses tahtası, canlı mikrofon ducking ve ses filtreleri sistemi başarıyla sanal ses kablosuna yönlendirilmiş; 126 adet birim test ile projenin iş kuralları ve hata toleransı doğrulanmıştır.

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
