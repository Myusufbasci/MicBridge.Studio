# MicBridge Studio — Varlık-İlişki (Entity-Relationship) Diyagramı

Bu belge, MicBridge Studio uygulamasının SQLite veritabanı şemasını, tablolar arasındaki ilişkileri ve Entity Framework Core Code-First yapılandırmasıyla tanımlanan kaskad silme kurallarını (Delete Behaviors) açıklamaktadır.

---

## 1. Veritabanı ER Diyagramı (Mermaid)

```mermaid
erDiagram
    Categories ||--o{ AudioTracks : "kategoriye sahiptir (1:N, Restrict)"
    AudioTracks ||--o{ AudioTrackTags : "ilişkilendirilir (1:N, Cascade)"
    Tags ||--o{ AudioTrackTags : "etiketler (1:N, Cascade)"
    AudioTracks ||--o{ SoundboardSlots : "slota atanır (1:N, SetNull)"
    AudioTracks ||--o{ ActivityLogs : "günlüğe işlenir (1:N, SetNull)"

    Categories {
        int Id PK "Otomatik Artan Birincil Anahtar"
        string Name UK "Kategori Adı (50 Karakter, Benzersiz)"
        string Description "Kategori Açıklaması (500 Karakter)"
        string IconKey "Arayüz Simge Anahtarı (50 Karakter)"
        datetime CreatedAt "Kayıt Tarihi (UTC)"
        datetime UpdatedAt "Son Güncellenme Tarihi (UTC)"
        bool IsActive "Aktiflik Durumu"
    }

    AudioTracks {
        int Id PK "Otomatik Artan Birincil Anahtar"
        string Title "Ses Parçası Başlığı (100 Karakter)"
        string FilePath "Disk Üzerindeki Dosya Yolu (500 Karakter)"
        double DurationSeconds "Ses Süresi (Saniye, 0 - 600)"
        long FileSizeKb "Dosya Boyutu (KB)"
        string Format "Ses Formatı (Wav, Mp3, Ogg, Flac)"
        int CategoryId FK "Bağlı Olduğu Kategori (Categories.Id)"
        int PlayCount "Toplam Oynatılma Sayısı"
        datetime CreatedAt "Kayıt Tarihi (UTC)"
        datetime UpdatedAt "Son Güncellenme Tarihi (UTC)"
        bool IsActive "Aktiflik Durumu"
    }

    Tags {
        int Id PK "Otomatik Artan Birincil Anahtar"
        string Name UK "Etiket Adı (30 Karakter, Benzersiz, Küçük Harf)"
        datetime CreatedAt "Kayıt Tarihi (UTC)"
        datetime UpdatedAt "Son Güncellenme Tarihi (UTC)"
        bool IsActive "Aktiflik Durumu"
    }

    AudioTrackTags {
        int AudioTrackId PK,FK "Ses Parçası Kimliği (AudioTracks.Id)"
        int TagId PK,FK "Etiket Kimliği (Tags.Id)"
    }

    SoundboardSlots {
        int Id PK "Otomatik Artan Birincil Anahtar"
        int SlotNumber UK "Slot Numarası (1 ile 3 arası, Benzersiz)"
        int AudioTrackId FK "Atanan Ses Parçası (Nullable, AudioTracks.Id)"
        string HotkeyChord "Tetikleyici Klavye Kısayolu (30 Karakter)"
        float Volume "Slot Ses Seviyesi (0.0 ile 1.0 arası)"
        bool TriggersDucking "Ducking Tetikler Mi"
        bool Loop "Döngüsel Çalma Modu"
        datetime CreatedAt "Kayıt Tarihi (UTC)"
        datetime UpdatedAt "Son Güncellenme Tarihi (UTC)"
        bool IsActive "Aktiflik Durumu"
    }

    VoicePresets {
        int Id PK "Otomatik Artan Birincil Anahtar"
        string PresetName "Preset Adı (50 Karakter)"
        double PitchShiftSemitones "Perde Kaydırma (-12..+12 Yarım Ton)"
        double GateThresholdDb "Gürültü Kapısı Eşiği (-90..0 dB)"
        double EqLowGainDb "Düşük Frekans Kazancı (-18..+18 dB)"
        double EqMidGainDb "Orta Frekans Kazancı (-18..+18 dB)"
        double EqHighGainDb "Yüksek Frekans Kazancı (-18..+18 dB)"
        double LimiterThresholdDb "Tepe Sınırlayıcı Eşiği (-30..0 dB)"
        bool IsAiGenerated "AI Tarafından Mı Üretildi"
        string Description "Açıklama veya İstem Metni (500 Karakter)"
        datetime CreatedAt "Kayıt Tarihi (UTC)"
        datetime UpdatedAt "Son Güncellenme Tarihi (UTC)"
        bool IsActive "Aktiflik Durumu"
    }

    ActivityLogs {
        int Id PK "Otomatik Artan Birincil Anahtar"
        datetime Timestamp "Olay Zamanı (UTC)"
        string ActionType "Aksiyon Türü (Play, Stop, Create, Update, Delete, AiPrompt)"
        string Description "Olay Başlığı ve Özeti (1000 Karakter)"
        string Details "Teknik Detaylar veya İstisna Metni (4000 Karakter)"
        int AudioTrackId FK "İlgili Ses Parçası (Nullable, AudioTracks.Id)"
        datetime CreatedAt "Kayıt Tarihi (UTC)"
        datetime UpdatedAt "Son Güncellenme Tarihi (UTC)"
        bool IsActive "Aktiflik Durumu"
    }
```

---

## 2. İlişkiler ve Silme Kuralları (Delete Behaviors & Referential Integrity)

Entity Framework Core Fluent API konfigürasyonlarında (`CategoryConfiguration`, `AudioTrackConfiguration`, `SoundboardSlotConfiguration`, `ActivityLogConfiguration`) tanımlanan ve SQLite üzerinde uygulanan silme kuralları şunlardır:

### 1. `Categories` -> `AudioTracks` (Bire-Çok / 1:N İlişki)
- **Yabancı Anahtar:** `AudioTracks.CategoryId` -> `Categories.Id`
- **Silme Kuralı:** `DeleteBehavior.Restrict`
- **Açıklama:** İçerisinde bir veya birden fazla ses parçası barındıran bir kategori silinemez. Silme işlemi çağrıldığında sistem referans bütünlüğü hatası verir. Kategorinin silinebilmesi için önce o kategoriye ait ses parçalarının başka bir kategoriye taşınması ya da silinmesi gerekir.

### 2. `AudioTracks` <-> `Tags` (Çoka-Çok / N:N İlişki)
- **Ara Bağlantı Tablosu:** `AudioTrackTags` (`AudioTrackId`, `TagId` birleşik birincil anahtar)
- **Silme Kuralı:**
  - `AudioTracks` silindiğinde: `DeleteBehavior.Cascade` (Parçaya ait etiket eşleşmeleri silinir, etiketlerin kendisi silinmez).
  - `Tags` silindiğinde: `DeleteBehavior.Cascade` (Etikete ait parça eşleşmeleri silinir, ses parçalarının kendisi silinmez).
- **Açıklama:** EF Core `UsingEntity` Fluent API yapılandırması ile yönetilmektedir.

### 3. `AudioTracks` -> `SoundboardSlots` (Bire-Çok / 1:N İlişki)
- **Yabancı Anahtar:** `SoundboardSlots.AudioTrackId` -> `AudioTracks.Id` (Boş geçilebilir / Nullable)
- **Silme Kuralı:** `DeleteBehavior.SetNull`
- **Açıklama:** Kütüphanedeki bir ses dosyası silindiğinde, o ses dosyasının atanmış olduğu soundboard slotu silinmez; slotun `AudioTrackId` değeri `NULL` yapılarak slot otomatik olarak "Boş" duruma getirilir. Böylece 3 favori slot mimarisi ve slot ayarları (kısayol, ses seviyesi, ducking, döngü vb.) korunur. Slot numaraları 1 ile 3 aralığındadır (Android eşlikçi uygulamasındaki 3 buton ile eşleşir); eski sürümlerden kalan fazla slot satırları açılışta `DbInitializer` tarafından otomatik olarak temizlenir.

### 4. `AudioTracks` -> `ActivityLogs` (Bire-Çok / 1:N İlişki)
- **Yabancı Anahtar:** `ActivityLogs.AudioTrackId` -> `AudioTracks.Id` (Boş geçilebilir / Nullable)
- **Silme Kuralı:** `DeleteBehavior.SetNull`
- **Açıklama:** Bir ses parçası silindiğinde geçmiş aktivite ve çalma logları kaybolmaz. Raporlama ve istatistik bütünlüğünü korumak adına log kaydındaki `AudioTrackId` referansı `NULL` olarak güncellenir.
