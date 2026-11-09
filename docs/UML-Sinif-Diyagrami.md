# MicBridge Studio — UML Sınıf Diyagramı

Bu belgede MicBridge Studio uygulamasının mimarisini oluşturan temel sınıflar, arayüzler, kalıtım zincirleri ve nesne yönelimli tasarım ilişkileri Mermaid sınıf diyagramları ve açıklamalarla sunulmaktadır.

---

## 1. Genel UML Sınıf Diyagramı (Mermaid)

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

    IAudioEngineService <|.. NAudioEngine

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

    HotkeyChord --> HotkeyModifiers
    NAudioEngine ..> AudioPeakSummary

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

---

## 2. Mimari Katmanların Rolleri ve Kalıtım Açıklamaları

### 2.1. Varlık Modeli (Domain Entities)
- `BaseEntity`: Bütün veritabanı varlıklarının ortak atasıdır. `Id`, `CreatedAt`, `UpdatedAt` ve `IsActive` durumlarını kapsüller. Çok biçimlilik (polymorphism) amacıyla `virtual string GetSummary()` metodunu tanımlar.
- `Category`, `AudioTrack`, `Tag`, `SoundboardSlot`, `VoicePreset` ve `ActivityLog` bu sınıftan türer ve kendi `GetSummary()` metodlarını `override` eder.

### 2.2. Veri Erişim Katmanı (Generic Repository Pattern)
- `IRepository<T>`: Veritabanı işlemleri için genel CRUD sözleşmesidir (`where T : BaseEntity`).
- `Repository<T>`: EF Core `AppDbContext` üzerinde çalışan generic implementasyondur.
- Özelleşmiş depolar (`AudioTrackRepository`, `SoundboardSlotRepository`, `TagRepository`, `ActivityLogRepository`): İlgili varlığa özgü `Include`, filtreleme ve gruplama sorgularını (`GetAllWithDetailsAsync`, `GetPlayStatisticsAsync` vb.) sağlar.

### 2.3. İş Mantığı Katmanı (Service Layer & Template Method)
- `BaseService<T>`: Şablon Metot (Template Method) desenini uygulayan soyut temel servis sınıfıdır. `AddAsync`, `UpdateAsync` ve `DeleteAsync` akışlarında doğrulama (`ValidateAsync`), kayıt işlemi ve olay günlüğüne polimorfik olarak yazma (`entity.GetSummary()`) adımlarını ortaklaştırır.
- Alt servisler (`CategoryService`, `AudioTrackService`, `VoicePresetService`): `ValidateAsync` ve `BeforeDeleteAsync` metotlarını ezerek iş kurallarını işletir.

### 2.4. Ses Motoru & Çok Biçimlilik (Audio Engine & Polymorphism)
- `IAudioPlayer`: Çok biçimliliğin ses katmanındaki temsilidir. `Play()`, `Stop()`, `IsPlaying` ve `Name` üyelerini barındırır.
- `SlotVoicePlayer`: Bellekteki (RAM) `CachedSound` ses dizisini miksere aktarır; sönümlenerek durma (fade-out) ve döngü (loop) mekanizmasını yürütür.
- `MicrophonePassthroughPlayer`: WASAPI donanım girişinden mikrofon sesini yakalar, örnekleme frekansını dönüştürür ve ses grafiğine sunar.
- `NAudioEngine`: `IAudioEngineService` arayüzünü uygular; `IAudioPlayer` üzerinden mikrofonu yönetir, 3 adet favori slot oynatıcısını ve kütüphane seslerini mikser üzerinde birleştirir ve DSP filtre zincirinden geçirerek çıkış aygıtına gönderir.
- `AudioPeakSummary`: Ses dalga formu önizlemesi için tepe noktalarını hesaplayan veri kaydıdır (`record`).

### 2.5. Hata Yönetimi Hiyerarşisi (Custom Exceptions)
- Tüm özel istisnalar `MicBridgeException` soyut temel sınıfından türer.
- Her istisna, kullanıcıya doğrudan gösterilmeye hazır Türkçe bir `UserMessage` taşır.
- `BaseStudioForm.RunSafeAsync` mekanizması bu istisnaları yakalayarak kullanıcıya anlaşılır DevExpress uyarı kutusu gösterir.

### 2.6. DevExpress Form, Sayfa ve Özel Kontrol Kalıtımı
- Formların ortak davranışları (hata yakalama, bekleme imleci, bildirimler) `BaseStudioForm` (`XtraForm`) içerisinde toplanmıştır. `DeckForm` ve `StudioForm` bu temel sınıftan türemiştir.
- Stüdyo sayfaları (`LibraryPage`, `FavoritesPage`, `PresetsPage`, `AiPage`, `ReportsPage`, `SettingsPage`), DevExpress `XtraUserControl` bileşeninden türeyen soyut `StudioPage` temel sınıfından kalıtım alır ve `OnActivated()` sanal metodunu ezerek çok biçimli (polymorphic) sayfa tazeleme gerçekleştirir.
- Özel kontroller DevExpress kontrollerinden türetilmiştir: `StudioButton` (`SimpleButton`), `StudioSlider` (`TrackBarControl`), `LevelMeter` (`ProgressBarControl`), `StudioPanel` (`PanelControl`), `FavoritePad`, `WaveformStrip`, `TrackListControl`, `TrackDetailPanel`, `LibraryGridControl` (`XtraUserControl`).
- Uygulama yaşam döngüsü ve sistem tepsisi `StudioAppContext` (`ApplicationContext`) ile yönetilir; sistem çapı kısayollar `HotkeyWindow` (`NativeWindow`) ve `HotkeyChord` ile ele alınır.
- Raporlar ortak başlık, font ve sayfa düzenini `StudioReportBase` (`XtraReport`) sınıfından devralır.
- Merkezi `StudioTheme` statik sınıfı, DevExpress SVG paletini ve renk belirteçlerini ("MicBridge Matte") tek bir noktadan yönetir.
