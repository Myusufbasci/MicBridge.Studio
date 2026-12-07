# MicBridge Studio — Veritabanı Tasarımı ve ER Diyagramı

Bu belge, **MicBridge Studio** (2. Sınıf Nesne Tabanlı Programlama Dönem Projesi) uygulamasının **SQLite + Entity Framework Core 8 (Code-First)** tabanlı ilişkisel veritabanı şemasını, tablo kısıtlarını, yabancı anahtar (FK) silme politikalarını ve başlangıç veri tohumlama (*seeding*) yapısını tanımlar.

Veritabanı bağlamı `MicBridge.DataAccess/Data/AppDbContext.cs` dosyasında (`OnModelCreating`, satır `22-95`), domain varlık sınıfları ise `MicBridge.Core/Entities/*.cs` altında tanımlanmıştır. Tüm tablolar ortak kimlik, denetim zaman damgası ve aktiflik alanlarını soyut `BaseEntity` (`MicBridge.Core/Entities/BaseEntity.cs:9-36`) sınıfından kalıtım alır.

---

## 1. Varlık-İlişki (ER) Diyagramı

Aşağıdaki Mermaid diyagramı 5 SQLite tablosunun tüm kolonlarını, birincil/yabancı/tekil anahtarlarını (`PK`, `FK`, `UK`) ve kardinalite ilişkilerini göstermektedir:

```mermaid
erDiagram
    Categories {
        int Id PK "Identity (BaseEntity)"
        string Name UK "Required, MaxLength(80)"
        string Description "MaxLength(500)"
        string IconKey "Required, MaxLength(50)"
        string ColorHex "Required, MaxLength(7) #RRGGBB"
        datetime CreatedAt "UTC (BaseEntity)"
        datetime UpdatedAt "Nullable UTC (BaseEntity)"
        bool IsActive "Default true (BaseEntity)"
    }

    AudioTracks {
        int Id PK "Identity (BaseEntity)"
        string Title "Required, MaxLength(150)"
        string FilePath "Required, MaxLength(500)"
        double DurationSeconds "Domain >= 0"
        double FileSizeKb "Domain >= 0"
        string Format "Required, MaxLength(16)"
        int CategoryId FK "Restrict -> Categories.Id"
        string Tags "MaxLength(400)"
        int PlayCount "Domain >= 0"
        float DefaultVolume "Domain [0.0, 1.0]"
        datetime CreatedAt "UTC (BaseEntity)"
        datetime UpdatedAt "Nullable UTC (BaseEntity)"
        bool IsActive "Default true (BaseEntity)"
    }

    SoundboardSlots {
        int Id PK "Identity (BaseEntity)"
        int SlotNumber UK "Domain 1..12, Unique Index"
        int AudioTrackId FK "Nullable, SetNull -> AudioTracks.Id"
        string CustomLabel "Nullable, MaxLength(60)"
        string HotkeyChord "Required, MaxLength(32)"
        float Volume "Domain [0.0, 1.0]"
        bool TriggersDucking "Global ducking tetikler"
        bool Loop "Dongu modu"
        string AccentColorHex "Nullable, MaxLength(7) #RRGGBB"
        int MobileFavoriteRank "Nullable, Domain 1..3"
        datetime CreatedAt "UTC (BaseEntity)"
        datetime UpdatedAt "Nullable UTC (BaseEntity)"
        bool IsActive "Default true (BaseEntity)"
    }

    VoicePresets {
        int Id PK "Identity (BaseEntity)"
        string PresetName "Required, MaxLength(80)"
        string Description "MaxLength(500)"
        float PitchShiftSemitones "Domain [-12.0, 12.0]"
        float GateThresholdDb "Domain [-90.0, 0.0]"
        float EqLowGainDb "Domain [-18.0, 18.0]"
        float EqMidGainDb "Domain [-18.0, 18.0]"
        float EqHighGainDb "Domain [-18.0, 18.0]"
        float LimiterThresholdDb "Domain [-24.0, 0.0]"
        bool IsAiGenerated "Gemini AI uretimi mi"
        datetime CreatedAt "UTC (BaseEntity)"
        datetime UpdatedAt "Nullable UTC (BaseEntity)"
        bool IsActive "Default true (BaseEntity)"
    }

    ActivityLogs {
        int Id PK "Identity (BaseEntity)"
        datetime Timestamp "Indexed (IX_ActivityLogs_Timestamp)"
        int ActionType "ActivityActionType Enum (0..9)"
        string Description "Required, MaxLength(300)"
        string Details "Nullable, MaxLength(2000)"
        int RelatedEntityId "Nullable iliskili kayit ID"
        datetime CreatedAt "UTC (BaseEntity)"
        datetime UpdatedAt "Nullable UTC (BaseEntity)"
        bool IsActive "Default true (BaseEntity)"
    }

    Categories ||--o{ AudioTracks : "1-to-N (DeleteBehavior.Restrict)"
    AudioTracks |o--o{ SoundboardSlots : "0..1-to-0..N (DeleteBehavior.SetNull)"
```

> **Not:** `VoicePresets` ve `ActivityLogs` tabloları bağımsız ana varlıklardır. `ActivityLogs.RelatedEntityId` alanı, silinmiş kayıtların geçmiş denetim (*audit*) izini kaybetmemek adına bilinçli olarak gevşek referans (*nullable int*) şeklinde tasarlanmıştır.

---

## 2. Tablo ve Kolon Sözlüğü

Tüm 5 tabloda `BaseEntity` (`MicBridge.Core/Entities/BaseEntity.cs:11-17`) sınıfından kalıtılan ortak alanlar:
- `Id` (`int` / `INTEGER`, **PK**, otomatik artan kimlik)
- `CreatedAt` (`DateTime` / `TEXT`, varsayılan `DateTime.UtcNow`)
- `UpdatedAt` (`DateTime?` / `TEXT NULL`, `Touch()` çağrısında güncellenir)
- `IsActive` (`bool` / `INTEGER`, varsayılan `true`)

### 2.1. `Categories` Tablosu
*Kaynak:* `MicBridge.Core/Entities/Category.cs:10-90`, `AppDbContext.cs:26-37`

| Kolon Adı | C# / SQLite Tipi | Kısıtlar (`EF Core` / `Domain`) | Açıklama |
|---|---|---|---|
| `Id` | `int` / `INTEGER` | `PK`, `NOT NULL`, `AUTOINCREMENT` | Benzersiz kategori kimliği (`BaseEntity`). |
| `Name` | `string` / `TEXT` | `Required`, `MaxLength(80)`, **Unique Index** (`AppDbContext.cs:36`), boş olamaz (`Category.cs:24-33`) | Kategori görünen adı (örn. `Reaksiyonlar`). |
| `Description` | `string` / `TEXT` | `MaxLength(500)` (`Category.cs:45-48`) | Kategoriye ait açıklama metni. |
| `IconKey` | `string` / `TEXT` | `Required`, `MaxLength(50)`, varsayılan `"music"` (`Category.cs:16,54-62`) | Vektörel SVG ikon anahtarı (`sparkle`, `gamepad`, `broadcast`, `music`). |
| `ColorHex` | `string` / `TEXT` | `Required`, `MaxLength(7)`, Regex `^#[0-9A-Fa-f]{6}$` (`Category.cs:12,64-82`) | Kategori ve soundboard kart vurgusu için HEX renk kodu. |
| `CreatedAt` | `DateTime` / `TEXT` | `NOT NULL` | Kaydın oluşturulma UTC zaman damgası. |
| `UpdatedAt` | `DateTime?` / `TEXT` | `NULL` | Son güncelleme UTC zaman damgası. |
| `IsActive` | `bool` / `INTEGER` | `NOT NULL`, varsayılan `1` | Yumuşak aktiflik (*soft-active*) bayrağı. |

*Navigasyon Özelliği:* `ICollection<AudioTrack> AudioTracks` (`Category.cs:84`) — bir kategorideki tüm ses parçaları.

---

### 2.2. `AudioTracks` Tablosu
*Kaynak:* `MicBridge.Core/Entities/AudioTrack.cs:11-172`, `AppDbContext.cs:39-53`

| Kolon Adı | C# / SQLite Tipi | Kısıtlar (`EF Core` / `Domain`) | Açıklama |
|---|---|---|---|
| `Id` | `int` / `INTEGER` | `PK`, `NOT NULL`, `AUTOINCREMENT` | Benzersiz ses parçası kimliği (`BaseEntity`). |
| `Title` | `string` / `TEXT` | `Required`, `MaxLength(150)`, boş olamaz (`AudioTrack.cs:22-40`) | Ses efektinin kütüphane ve soundboard üzerindeki başlığı. |
| `FilePath` | `string` / `TEXT` | `Required`, `MaxLength(500)`, boş olamaz (`AudioTrack.cs:42-60`) | Disk üzerindeki ses dosyasının mutlak yolu (`.wav`, `.mp3` vb.). |
| `DurationSeconds` | `double` / `REAL` | `Domain >= 0`, `NaN/Infinity` yasak (`AudioTrack.cs:62-74`) | Ses dosyasının saniye cinsinden süresi. |
| `FileSizeKb` | `double` / `REAL` | `Domain >= 0`, `NaN/Infinity` yasak (`AudioTrack.cs:76-88`) | Ses dosyasının kilobayt (KB) cinsinden boyutu. |
| `Format` | `string` / `TEXT` | `Required`, `MaxLength(16)`, büyük harfe normalize, varsayılan `"WAV"` (`AudioTrack.cs:90-98`) | Dosya biçimi (`WAV`, `MP3`, `OGG` vb.). |
| `CategoryId` | `int` / `INTEGER` | `FK -> Categories.Id`, `NOT NULL`, `DeleteBehavior.Restrict` (`AppDbContext.cs:49-52`) | Ses parçasının bağlı olduğu kategori kimliği. |
| `Tags` | `string` / `TEXT` | `MaxLength(400)` (`AudioTrack.cs:104-117`) | Virgül veya boşlukla ayrılmış arama/AI etiketleri (`#zafer,#alkis`). |
| `PlayCount` | `int` / `INTEGER` | `Domain >= 0` (`AudioTrack.cs:119-131`) | Toplam oynatılma sayacı (raporlama ve analitik için). |
| `DefaultVolume` | `float` / `REAL` | `Domain [0.0, 1.0]`, aksi halde `InvalidAudioVolumeException` (`AudioTrack.cs:136-148`) | Normalize varsayılan oynatma ses seviyesi (`0.0`–`1.0`). |
| `CreatedAt` / `UpdatedAt` / `IsActive` | `BaseEntity` | `NOT NULL` / `NULL` / `NOT NULL` | Ortak denetim ve aktiflik alanları. |

*Navigasyon Özellikleri:* `Category? Category` (`AudioTrack.cs:102`), `ICollection<SoundboardSlot> SoundboardSlots` (`AudioTrack.cs:150`).

---

### 2.3. `SoundboardSlots` Tablosu
*Kaynak:* `MicBridge.Core/Entities/SoundboardSlot.cs:11-179`, `AppDbContext.cs:55-74`

| Kolon Adı | C# / SQLite Tipi | Kısıtlar (`EF Core` / `Domain`) | Açıklama |
|---|---|---|---|
| `Id` | `int` / `INTEGER` | `PK`, `NOT NULL`, `AUTOINCREMENT` | Benzersiz slot kayıt kimliği (`BaseEntity`). |
| `SlotNumber` | `int` / `INTEGER` | **Unique Index** (`AppDbContext.cs:68`), `Domain 1..12` (`SoundboardSlot.cs:13-14,27-42`) | 4×3 Stream Deck ızgarasındaki kalıcı pad numarası (`1`–`12`). |
| `AudioTrackId` | `int?` / `INTEGER` | `FK -> AudioTracks.Id`, `NULL`, `DeleteBehavior.SetNull` (`AppDbContext.cs:70-73`) | Slota atanmış ses parçası (`NULL` ise slot boştur). |
| `CustomLabel` | `string?` / `TEXT` | `NULL`, `MaxLength(60)` (`SoundboardSlot.cs:48-70`) | İsteğe bağlı özel pad etiketi (boşsa `AudioTrack.Title` kullanılır). |
| `HotkeyChord` | `string` / `TEXT` | `Required`, `MaxLength(32)`, varsayılan `"F1"` (`SoundboardSlot.cs:22,72-88`) | Klavye kısayol tuşu (`F1`–`F12`). |
| `Volume` | `float` / `REAL` | `Domain [0.0, 1.0]`, aksi halde `InvalidAudioVolumeException` (`SoundboardSlot.cs:93-105`) | Slot bazlı oynatma ses seviyesi. |
| `TriggersDucking` | `bool` / `INTEGER` | `NOT NULL` (`SoundboardSlot.cs:107`) | `true` ise bu slot çalarken mikrofon sesini otomatik kısar (*ducking*). |
| `Loop` | `bool` / `INTEGER` | `NOT NULL` (`SoundboardSlot.cs:109`) | `true` ise ses parçasını döngüde çalar (`LoopingAudioStream`). |
| `AccentColorHex` | `string?` / `TEXT` | `NULL`, `MaxLength(7)`, Regex `^#[0-9A-Fa-f]{6}$` (`SoundboardSlot.cs:114-136`) | Slot bazlı özel vurgu rengi (boşsa kategori veya tema rengi kullanılır). |
| `MobileFavoriteRank` | `int?` / `INTEGER` | `NULL`, `Domain 1..3` (`SoundboardSlot.cs:15-16,141-156`) | Android hızlı favori sırası (`1=▲ Üçgen`, `2=■ Kare`, `3=★ Yıldız`). |
| `CreatedAt` / `UpdatedAt` / `IsActive` | `BaseEntity` | `NOT NULL` / `NULL` / `NOT NULL` | Ortak denetim ve aktiflik alanları. |

*EF Core Tarafından Yoksayılan Hesaplanmış Özellikler (`AppDbContext.cs:64-66`):*
- `MobileFavoriteShape` (`SoundboardSlot.cs:158-164`): `MobileFavoriteRank` değerini `MobileFavoriteShape` enumuna dönüştürür.
- `IsAssigned` (`SoundboardSlot.cs:166`): `AudioTrackId.HasValue` sonucunu döndürür.
- `DisplayLabel` (`SoundboardSlot.cs:168-171`): `CustomLabel` → `AudioTrack?.Title` → `"Slot {SlotNumber}"` önceliğiyle etiket üretir.

---

### 2.4. `VoicePresets` Tablosu
*Kaynak:* `MicBridge.Core/Entities/VoicePreset.cs:9-111`, `AppDbContext.cs:76-83`

| Kolon Adı | C# / SQLite Tipi | Kısıtlar (`EF Core` / `Domain`) | Açıklama |
|---|---|---|---|
| `Id` | `int` / `INTEGER` | `PK`, `NOT NULL`, `AUTOINCREMENT` | Benzersiz ses profili kimliği (`BaseEntity`). |
| `PresetName` | `string` / `TEXT` | `Required`, `MaxLength(80)`, boş olamaz (`VoicePreset.cs:20-38`) | Ses DSP profilinin adı (örn. `Radyo Spikeri`). |
| `Description` | `string` / `TEXT` | `MaxLength(500)` (`VoicePreset.cs:40-53`) | Profilin ses karakteristiğini anlatan kısa açıklama. |
| `PitchShiftSemitones` | `float` / `REAL` | `Domain [-12.0, 12.0]` (`VoicePreset.cs:55-59`) | Yarım ton (*semitone*) cinsinden perde kaydırma miktarı. |
| `GateThresholdDb` | `float` / `REAL` | `Domain [-90.0, 0.0]`, varsayılan `-45.0` (`VoicePreset.cs:14,61-65`) | Gürültü kapısı (*Noise Gate*) eşik değeri (dB). |
| `EqLowGainDb` | `float` / `REAL` | `Domain [-18.0, 18.0]` (`VoicePreset.cs:67-71`) | 3 bantlı BiQuad EQ — Bas (120 Hz) kazanç değeri (dB). |
| `EqMidGainDb` | `float` / `REAL` | `Domain [-18.0, 18.0]` (`VoicePreset.cs:73-77`) | 3 bantlı BiQuad EQ — Orta (1 kHz) kazanç değeri (dB). |
| `EqHighGainDb` | `float` / `REAL` | `Domain [-18.0, 18.0]` (`VoicePreset.cs:79-83`) | 3 bantlı BiQuad EQ — Tiz (6 kHz) kazanç değeri (dB). |
| `LimiterThresholdDb` | `float` / `REAL` | `Domain [-24.0, 0.0]`, varsayılan `-1.0` (`VoicePreset.cs:18,85-89`) | Çıkış koruyucu (*Master Limiter*) eşik değeri (dB). |
| `IsAiGenerated` | `bool` / `INTEGER` | `NOT NULL` (`VoicePreset.cs:91`) | Google Gemini AI tarafından üretilip kaydedildiyse `true`. |
| `CreatedAt` / `UpdatedAt` / `IsActive` | `BaseEntity` | `NOT NULL` / `NULL` / `NOT NULL` | Ortak denetim ve aktiflik alanları. |

---

### 2.5. `ActivityLogs` Tablosu
*Kaynak:* `MicBridge.Core/Entities/ActivityLog.cs:10-46`, `AppDbContext.cs:85-94`

| Kolon Adı | C# / SQLite Tipi | Kısıtlar (`EF Core` / `Domain`) | Açıklama |
|---|---|---|---|
| `Id` | `int` / `INTEGER` | `PK`, `NOT NULL`, `AUTOINCREMENT` | Benzersiz denetim kaydı kimliği (`BaseEntity`). |
| `Timestamp` | `DateTime` / `TEXT` | **Index** (`AppDbContext.cs:93`), varsayılan `DateTime.UtcNow` | Olayın gerçekleştiği UTC zaman damgası (kronolojik sorgular için indekslenmiştir). |
| `ActionType` | `ActivityActionType` / `INTEGER` | `NOT NULL`, Enum (`0..9`, `ActivityActionType.cs:6-18`) | Olay türü (`Play`, `Stop`, `SlotAssigned`, `SlotCleared`, `TrackAdded`, `TrackUpdated`, `TrackDeleted`, `PresetApplied`, `AiPrompt`, `System`). |
| `Description` | `string` / `TEXT` | `Required`, `MaxLength(300)`, boş olamaz (`ActivityLog.cs:18-36`) | Olayın insan tarafından okunabilir kısa özeti. |
| `Details` | `string?` / `TEXT` | `NULL`, `MaxLength(2000)` (`AppDbContext.cs:91`) | Opsiyonel teknik ayrıntılar (EQ değerleri, API durumu vb.). |
| `RelatedEntityId` | `int?` / `INTEGER` | `NULL` (`ActivityLog.cs:40`) | İlgili `AudioTrack`, `SoundboardSlot` veya `VoicePreset` kaydının ID'si. |
| `CreatedAt` / `UpdatedAt` / `IsActive` | `BaseEntity` | `NOT NULL` / `NULL` / `NOT NULL` | Ortak denetim ve aktiflik alanları. |

---

## 3. İlişkiler ve Silme (Cascade) Politikaları

| Üst Tablo (Parent) | Alt Tablo (Child) | Kardinalite | Yabancı Anahtar | EF Core Silme Politikası | Tasarım Gerekçesi |
|---|---|---|---|---|---|
| `Categories` | `AudioTracks` | `1 : N` | `AudioTracks.CategoryId` (`NOT NULL`) | `DeleteBehavior.Restrict` (`AppDbContext.cs:52`) | İçinde hâlâ ses parçası bulunan bir kategorinin yanlışlıkla silinerek kütüphanedeki seslerin topluca yok edilmesini (*cascade data loss*) önler. Kullanıcı önce sesleri başka kategoriye taşımalı veya silmelidir. |
| `AudioTracks` | `SoundboardSlots` | `0..1 : 0..N` | `SoundboardSlots.AudioTrackId` (`NULL`) | `DeleteBehavior.SetNull` (`AppDbContext.cs:73`) | Kütüphaneden bir ses parçası silindiğinde, o sese bağlı soundboard slotunun (`F1`–`F12`) **silinmesi veya FK hatası fırlatarak uygulamayı çökertmesi istenmez**. Bunun yerine `AudioTrackId = NULL` atanarak slot güvenli biçimde "Boş" duruma geçer ve sabit 12-slot ızgara bütünlüğü korunur. |

---

## 4. Otomatik Veri Tohumlama (*Seeding*) ve Sentezlenen Başlangıç Sesleri

Uygulama ilk kez başlatıldığında `Program.cs:169` üzerinden `DbInitializer.InitializeAsync(dbContext, samplesDir)` (`MicBridge.DataAccess/Seed/DbInitializer.cs:18-230`) çağrılır. İşlem **idempotent** (tekrar çalıştırıldığında veri çoğaltmayan) yapıdadır:

1. **Şema ve Başlangıç WAV Üretimi (`DbInitializer.cs:25-27`, `SampleAudioGenerator.cs:21-60`):**
   - `db.Database.EnsureCreatedAsync()` ile SQLite dosyası (`%LOCALAPPDATA%\MicBridgeStudio\micbridge.db`) ve 5 tablo otomatik oluşturulur.
   - `SampleAudioGenerator.EnsureSamplesGenerated(samplesDirectory)` harici hiçbir ses dosyasına bağımlı olmadan saf C# ile **44100 Hz, 16-bit PCM Mono** biçiminde **9 adet stüdyo WAV dosyası** sentezler.

2. **Tohumlanan Başlangıç Kayıtları (`DbInitializer.cs:34-229`):**
   - **4 Kategori (`L35-62`):**
     - `Reaksiyonlar` (`#10B981`, `sparkle`)
     - `Oyun Efektleri` (`#3B82F6`, `gamepad`)
     - `Yayın & Bildirim` (`#F59E0B`, `broadcast`)
     - `Müzik & Giriş` (`#EC4899`, `music`)
   - **9 Sentezlenmiş WAV Ses Parçası (`L87-98`):**
     1. `Zafer Fanfarı` (`victory_fanfare.wav`, 1.20s, 24 oynatma, `Reaksiyonlar`)
     2. `Alkış Çanı` (`applause_chime.wav`, 1.30s, 18 oynatma, `Reaksiyonlar`)
     3. `Retro Lazer` (`retro_laser.wav`, 0.50s, 15 oynatma, `Oyun Efektleri`)
     4. `Dramatik Korna` (`dramatic_horn.wav`, 1.10s, 21 oynatma, `Yayın & Bildirim`)
     5. `Komedi Rimshot` (`comedy_rimshot.wav`, 0.85s, 19 oynatma, `Reaksiyonlar`)
     6. `Yayın Bildirimi` (`stream_alert.wav`, 0.75s, 14 oynatma, `Yayın & Bildirim`)
     7. `Telsiz Anlaşıldı` (`radio_roger.wav`, 0.45s, 9 oynatma, `Yayın & Bildirim`)
     8. `Oyun Güçlendirme` (`game_powerup.wav`, 0.80s, 12 oynatma, `Oyun Efektleri`)
     9. `Stüdyo Giriş Pedi` (`studio_intro_pad.wav`, 1.80s, 6 oynatma, `Müzik & Giriş`)
   - **12 Soundboard Slotu (`L106-121`):**
     - `F1`–`F12` kısayollarına bağlı 12 sabit slot.
     - **Slot 1–9:** Yukarıdaki 9 başlangıç parçasına önceden atanmıştır (`TriggersDucking = true` → Slot 1, 4, 6).
     - **Slot 1–3 (Mobil Hızlı Favoriler):** `MobileFavoriteRank` değerleri sırasıyla `1` (`▲ Üçgen`), `2` (`■ Kare`), `3` (`★ Yıldız`) olarak tanımlıdır.
     - **Slot 10–12:** Canlı sunum ve sürükle-bırak (*drag-and-drop*) atama demosu için bilinçli olarak boş (`AudioTrackId = null`) bırakılmıştır.
   - **4 Yerleşik Ses Profili (`L126-176`):**
     - `Doğal Stüdyo`, `Radyo Spikeri`, `Askeri Telsiz`, `Sıcak Podcast` (tümü `IsAiGenerated = false`).
   - **6 Başlangıç Aktivite Kaydı (`L182-226`):**
     - `System` (kurulum), `PresetApplied` (`Radyo Spikeri`), `Play` (`Zafer Fanfarı` — Slot 1), `Play` (`Dramatik Korna` — Slot 4), `SlotAssigned` (Mobil Favoriler 1..3), `AiPrompt` (Gemini AI doğrulaması).
