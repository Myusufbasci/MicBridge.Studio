# MicBridge Studio — Nesne Yönelimli Programlama (OOP) İlkeleri ve Kod İncelemesi

Bu belgede, 2. Sınıf Nesne Yönelimli Programlama (OOP) dersi değerlendirme kriterleri doğrultusunda MicBridge Studio projesinde uygulanan temel OOP kavramları, bu kavramların kaynak koddaki kesin dosya ve satır konumları ve mimarideki işlevleri ayrıntılı olarak listelenmiştir.

---

## 1. OOP Kavramları Özeti ve Kod Haritası

| Kavram | Nerede (Dosya : Satır) | Açıklama |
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

## 2. Detaylı OOP İncelemesi ve Tasarım Desenleri

### 2.1. Kapsülleme (Encapsulation) & Savunmacı Programlama (Defensive Programming)
Varlık modellerinde (`AudioTrack`, `Category`, `SoundboardSlot`, `VoicePreset`) verilerin doğrudan `public` alanlar olarak açılması yerine gizli (`private`) alanlarda tutulması ve özellik (`property`) setter bloklarında katı iş kurallarıyla denetlenmesi sağlanmıştır:
- `SoundboardSlot.Volume`: 0.0 ile 1.0 arasında değilse anında `InvalidAudioVolumeException` fırlatılır.
- `SoundboardSlot.SlotNumber`: 1 ile 3 arasında değilse `EntityValidationException` fırlatılır.
- `Category.Name`: Boş veya sadece boşluktan oluşamaz; `Trim()` işleminden sonra 2 ile 50 karakter arasında olmalıdır.
- `AudioTrack.DurationSeconds`: 0'dan büyük ve en fazla 600 saniye (10 dakika) olabilir.
- `VoicePreset.PitchShiftSemitones`: -12 ile +12 yarım ton aralığı dışındaysa `EntityValidationException` fırlatılır.

### 2.2. Şablon Metot Deseni (Template Method Pattern)
`MicBridge.Business/Services/BaseService<T>` sınıfı, nesne yönelimli tasarımın en güçlü desenlerinden biri olan Şablon Metot desenini uygular:
- `AddAsync`, `UpdateAsync` ve `DeleteAsync` metotlarının genel algoritma iskeleti temel sınıfta tanımlıdır.
- Alt sınıflar (`CategoryService`, `AudioTrackService`, `VoicePresetService`) algoritmanın özelleşen adımlarını `ValidateAsync(T entity)` ve `BeforeDeleteAsync(T entity)` sanal metotlarını ezerek doldurur.
- İşlem tamamlandığında `entity.GetSummary()` polimorfik çağrısı ile ilgili nesneye özgü Türkçe özet metin otomatik olarak `ActivityLog` tablosuna kaydedilir.

### 2.3. Çok Biçimlilik (Polymorphism) Stratejisi
Projede hem kalıtım hem arayüz tabanlı çok biçimlilik mekanizmaları kullanılmıştır:
1. **Kalıtım Temelli Çok Biçimlilik (Inheritance-based Polymorphism):**
   - `BaseEntity` tarafından sunulan `virtual string GetSummary()` metodu; her varlık sınıfı tarafından kendi kimlik ve özet alanlarını açıklayacak şekilde ezilmiştir (`override`). Servis katmanı nesnenin gerçek sınıfını bilmeksizin bu metodu çağırabilir.
   - `StudioPage` soyut temel sınıfı tarafından sunulan `virtual void OnActivated()` metodu; her sayfa (`LibraryPage`, `FavoritesPage`, `PresetsPage`, `SettingsPage`) tarafından ezilerek sayfa ekranda aktifleştiğinde verilerin tazelenmesini sağlar. `StudioForm.ShowPage` yönlendiricisi, somut sayfa tipini bilmeden polimorfik olarak `content.OnActivated()` metodunu çağırır.
2. **Arayüz Temelli Çok Biçimlilik (Interface-based Polymorphism):**
   - `IAudioPlayer` arayüzü; hem RAM'de önbelleğe alınmış slot sesini oynatan `SlotVoicePlayer` sınıfı tarafından, hem de Windows donanım mikrofonunu yakalayan `MicrophonePassthroughPlayer` sınıfı tarafından uygulanmıştır. `NAudioEngine` ses motoru, ses kaynaklarını `IAudioPlayer` referansıyla yönetir ve `Play()`, `Stop()` işlemlerini arayüz üzerinden çok biçimli yürütür.

### 2.4. DevExpress Kontrol ve Form Kalıtımı
- Formların ortak davranışları (hata yakalama `RunSafeAsync`, bekleme imleci kontrolü, `INotificationService` bildirimleri) `BaseStudioForm` (`XtraForm`) içerisinde toplanmıştır. `DeckForm` ve `StudioForm` bu temel sınıftan türemiştir.
- Stüdyo sayfaları DevExpress `XtraUserControl` bileşeninden türeyen soyut `StudioPage` temel sınıfından türetilmiştir.
- Özel stüdyo kontrolleri doğrudan DevExpress bileşenlerinden türetilmiştir: `StudioButton : SimpleButton`, `StudioSlider : TrackBarControl`, `LevelMeter : ProgressBarControl`, `StudioPanel : PanelControl`, `FavoritePad : XtraUserControl`, `WaveformStrip : XtraUserControl`, `TrackListControl : XtraUserControl`, `TrackDetailPanel : XtraUserControl`, `LibraryGridControl : XtraUserControl`.
