# MicBridge Studio — Mimari ve UML Sınıf Diyagramları

Bu belge, **MicBridge Studio** uygulamasının **N-Katmanlı (N-Tier)** yazılım mimarisini ve her katmandaki sınıf, arayüz, kalıtım ve bağımlılık ilişkilerini UML sınıf diyagramlarıyla belgelemektedir.

---

## 1. Yüksek Seviye N-Katmanlı Mimari (N-Tier)

Proje, bağımlılık yönünün daima iç katmana (`MicBridge.Core`) doğru aktığı 4 ana katmandan ve 1 xUnit test projesinden (`MicBridge.Tests`) oluşur.

```mermaid
flowchart TD
    UI["MicBridge.UI (net8.0-windows) - DevExpress 26.1.6 WinForms + Ribbon + XtraReport"]
    BUS["MicBridge.Business (net8.0-windows) - CRUD Servisleri + NAudio DSP + Gemini AI"]
    DA["MicBridge.DataAccess (net8.0) - EF Core 8 + Repository + UnitOfWork + Seed"]
    CORE["MicBridge.Core (net8.0) - Entities + Interfaces + Exceptions + DTOs + Theme Tokens"]

    SQLITE[("SQLite 3 - micbridge.db")]
    NAUDIO["NAudio 2.2.1 - WASAPI / WaveIn / MixingSampleProvider"]
    GEMINI["Google Gemini REST API - gemini-4-hydrogen (HttpClient)"]
    DEVEX["DevExpress WinForms 26.1.6 - WXI SvgPalette + Ribbon + Grid + Tile + Report"]

    UI --> BUS
    UI --> DA
    UI --> CORE
    BUS --> DA
    BUS --> CORE
    DA --> CORE

    DA --> SQLITE
    BUS --> NAUDIO
    BUS --> GEMINI
    UI --> DEVEX
```

---

## 2. Çekirdek Katman: Varlıklar, Özel İstisnalar ve Tema Tokenları (`MicBridge.Core`)

```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +bool IsActive
        +Touch() void
        +GetSummary()* string
        +ToString() string
    }

    class Category {
        -string _name
        -string _description
        -string _iconKey
        -string _colorHex
        +string Name
        +string Description
        +string IconKey
        +string ColorHex
        +ICollection~AudioTrack~ AudioTracks
        +GetSummary() string
    }

    class AudioTrack {
        -string _title
        -string _filePath
        -double _durationSeconds
        -double _fileSizeKb
        -string _format
        -string _tags
        -int _playCount
        -float _defaultVolume
        +int CategoryId
        +Category? Category
        +ICollection~SoundboardSlot~ SoundboardSlots
        +GetTagList() IReadOnlyList~string~
        +GetSummary() string
    }

    class SoundboardSlot {
        -int _slotNumber
        -string? _customLabel
        -string _hotkeyChord
        -float _volume
        -string? _accentColorHex
        -int? _mobileFavoriteRank
        +int? AudioTrackId
        +AudioTrack? AudioTrack
        +bool TriggersDucking
        +bool Loop
        +MobileFavoriteShape MobileFavoriteShape
        +bool IsAssigned
        +string DisplayLabel
        +GetSummary() string
    }

    class VoicePreset {
        -string _presetName
        -string _description
        -float _pitchShiftSemitones
        -float _gateThresholdDb
        -float _eqLowGainDb
        -float _eqMidGainDb
        -float _eqHighGainDb
        -float _limiterThresholdDb
        +bool IsAiGenerated
        -ValidateRange(value, min, max, prop) float
        +GetSummary() string
    }

    class ActivityLog {
        -string _description
        +DateTime Timestamp
        +ActivityActionType ActionType
        +string Description
        +string? Details
        +int? RelatedEntityId
        +GetSummary() string
    }

    BaseEntity <|-- Category
    BaseEntity <|-- AudioTrack
    BaseEntity <|-- SoundboardSlot
    BaseEntity <|-- VoicePreset
    BaseEntity <|-- ActivityLog

    Category "1" --> "0..*" AudioTrack : AudioTracks
    AudioTrack "0..1" --> "0..*" SoundboardSlot : SoundboardSlots

    class Exception {
        <<System>>
    }

    class MicBridgeException {
        +string ErrorCode
    }

    class EntityValidationException {
        <<sealed>>
        +string EntityName
        +string PropertyName
    }

    class InvalidAudioVolumeException {
        <<sealed>>
        +float AttemptedVolume
    }

    class AudioFileNotFoundException {
        <<sealed>>
        +string FilePath
    }

    class SlotAlreadyAssignedException {
        <<sealed>>
        +int SlotNumber
        +int? ExistingAudioTrackId
    }

    class AiServiceUnavailableException {
        <<sealed>>
        +int? StatusCode
    }

    Exception <|-- MicBridgeException
    MicBridgeException <|-- EntityValidationException
    MicBridgeException <|-- InvalidAudioVolumeException
    MicBridgeException <|-- AudioFileNotFoundException
    MicBridgeException <|-- SlotAlreadyAssignedException
    MicBridgeException <|-- AiServiceUnavailableException

    class StudioPalette {
        <<sealed record>>
        +StudioThemeMode Mode
        +string Name
        +string BackgroundHex
        +string SurfaceHex
        +string AccentHex
        +AccentSurfaceTint(alpha) Color
    }

    class StudioPaletteTokens {
        <<static>>
        +string DefaultAccentHex
        +IReadOnlyList~AccentPreset~ PresetAccents
        +StudioPalette Dark
        +StudioPalette WarmCream
        +NormalizeOpaqueHex(hex) string
    }

    class StudioShapeTokens {
        <<static>>
        +int PadCornerRadiusPx
        +int CardCornerRadiusPx
        +int ButtonCornerRadiusPx
        +ScaleLogicalPx(logicalPx, deviceDpi) int
        +ClampCornerRadius(radiusPx, w, h) int
    }

    class StudioUserPreferences {
        <<sealed>>
        +StudioThemeMode ThemeMode
        +string AccentHex
        +int? MicUnmuteTrackId
        +int? MicMuteTrackId
        +Load(filePath) StudioUserPreferences
        +Save(preferences, filePath) void
        +ResetAppearanceToDefaults() void
    }

    StudioPaletteTokens ..> StudioPalette : builds
    StudioUserPreferences ..> StudioPaletteTokens : normalizes
```

---

## 3. Veri Erişim ve İş Mantığı Katmanları (`MicBridge.DataAccess` & `MicBridge.Business`)

```mermaid
classDiagram
    class IRepository~T~ {
        <<interface>>
        +GetByIdAsync(id) Task~T~
        +GetAllAsync() Task~IReadOnlyList~
        +FindAsync(predicate) Task~IReadOnlyList~
        +FirstOrDefaultAsync(predicate) Task~T~
        +AnyAsync(predicate) Task~bool~
        +CountAsync(predicate) Task~int~
        +AddAsync(entity) Task
        +AddRangeAsync(entities) Task
        +Update(entity) void
        +Remove(entity) void
        +SaveChangesAsync() Task~int~
    }

    class Repository~T~ {
        #AppDbContext Context
        #DbSet~T~ DbSet
        +GetByIdAsync(id)* Task~T~
        +GetAllAsync()* Task~IReadOnlyList~
        +FindAsync(predicate)* Task~IReadOnlyList~
        +FirstOrDefaultAsync(predicate)* Task~T~
        +Update(entity)* void
    }

    class CategoryRepository {
        +GetAllAsync() Task~IReadOnlyList~
        +GetByIdAsync(id) Task~Category~
    }

    class AudioTrackRepository {
        +GetAllAsync() Task~IReadOnlyList~
        +GetByIdAsync(id) Task~AudioTrack~
        +FindAsync(predicate) Task~IReadOnlyList~
        +FirstOrDefaultAsync(predicate) Task~AudioTrack~
    }

    class SoundboardSlotRepository {
        +GetAllAsync() Task~IReadOnlyList~
        +GetByIdAsync(id) Task~SoundboardSlot~
        +FindAsync(predicate) Task~IReadOnlyList~
        +FirstOrDefaultAsync(predicate) Task~SoundboardSlot~
    }

    class IUnitOfWork {
        <<interface>>
        +IRepository~Category~ Categories
        +IRepository~AudioTrack~ AudioTracks
        +IRepository~SoundboardSlot~ SoundboardSlots
        +IRepository~VoicePreset~ VoicePresets
        +IRepository~ActivityLog~ ActivityLogs
        +Repository~T~() IRepository~T~
        +SaveChangesAsync() Task~int~
    }

    class UnitOfWork {
        -AppDbContext _context
        -ConcurrentDictionary _repositories
        +SaveChangesAsync() Task~int~
        +Dispose() void
    }

    IRepository~T~ <|.. Repository~T~
    Repository~T~ <|-- CategoryRepository
    Repository~T~ <|-- AudioTrackRepository
    Repository~T~ <|-- SoundboardSlotRepository
    IUnitOfWork <|.. UnitOfWork
    UnitOfWork *-- CategoryRepository
    UnitOfWork *-- AudioTrackRepository
    UnitOfWork *-- SoundboardSlotRepository

    class BaseService~T~ {
        <<abstract>>
        #IUnitOfWork UnitOfWork
        #IRepository~T~ Repository
        #FindByIdCoreAsync(id)* Task~T~
        #GetAllCoreAsync()* Task~IReadOnlyList~
        #EnsureNotNull(entity, name, prop, msg) TEntity
        #EnsurePositiveId(id, name, prop) void
        #LogActivityAsync(action, desc, details, relatedId) Task
    }

    class CategoryService
    class AudioTrackService
    class SoundboardService
    class VoicePresetService
    class ActivityLogService

    BaseService~T~ <|-- CategoryService
    BaseService~T~ <|-- AudioTrackService
    BaseService~T~ <|-- SoundboardService
    BaseService~T~ <|-- VoicePresetService
    BaseService~T~ <|-- ActivityLogService
    BaseService~T~ --> IUnitOfWork : uses

    class IAudioEngineService {
        <<interface>>
        +GetInputDevices() IReadOnlyList~AudioDeviceDto~
        +GetOutputDevices() IReadOnlyList~AudioDeviceDto~
        +StartMonitoring() void
        +StopMonitoring() void
        +PlaySlot(slot) void
        +StopAll() void
        +ApplyPreset(preset) void
    }

    class NAudioEngineService {
        <<sealed>>
        -ConcurrentDictionary _activeSlots
        -MixingSampleProvider _mixer
        -StudioDspSampleProvider _micDsp
        -MeteringSampleProvider _outputMeter
    }

    class ISampleProvider {
        <<NAudio Interface>>
        +WaveFormat WaveFormat
        +Read(buffer, offset, count) int
    }

    class StudioDspSampleProvider {
        <<sealed>>
        +Read(buffer, offset, count) int
    }

    class MeteringSampleProvider {
        <<sealed>>
        +Read(buffer, offset, count) int
    }

    IAudioEngineService <|.. NAudioEngineService
    ISampleProvider <|.. StudioDspSampleProvider
    ISampleProvider <|.. MeteringSampleProvider
    NAudioEngineService *-- StudioDspSampleProvider
    NAudioEngineService *-- MeteringSampleProvider

    class IAiAssistantService {
        <<interface>>
        +bool IsApiKeyConfigured
        +GenerateVoicePresetAsync(prompt) Task~AiPresetSuggestionDto~
        +SuggestTagsAsync(title, categories) Task~AiTagSuggestionDto~
        +SearchSoundSemanticAsync(query, tracks) Task~IReadOnlyList~
    }

    class GeminiAiService {
        <<sealed>>
        -IConfiguration _configuration
        -HttpClient _httpClient
    }

    class GeminiAiFallback {
        <<static>>
        +GenerateOfflineDemoPreset(prompt) AiPresetSuggestionDto
        +SuggestOfflineTags(title, categories) AiTagSuggestionDto
        +SearchOfflineSemantic(query, tracks) IReadOnlyList~AiSearchResultDto~
    }

    IAiAssistantService <|.. GeminiAiService
    GeminiAiService ..> GeminiAiFallback : offline fallback
```

---

## 4. Sunum ve DevExpress Arayüz Katmanı (`MicBridge.UI`)

```mermaid
classDiagram
    class RibbonForm {
        <<DevExpress>>
    }

    class XtraUserControl {
        <<DevExpress>>
    }

    class XtraForm {
        <<DevExpress>>
    }

    class XtraReport {
        <<DevExpress>>
    }

    class IStudioThemeAware {
        <<interface>>
        +ApplyTheme(palette) void
    }

    class BaseStudioForm {
        -bool _subscribedToTheme
        +ApplyTheme(palette)* void
        #ApplyThemeToChildren(parent, palette) void
    }

    class MainStudioRibbonForm {
        <<sealed>>
        -SoundboardPanelControl _soundboardPanel
        -LiveMixerPanelControl _liveMixerPanel
        -LibraryGridControl _libraryControl
        -AiStudioControl _aiStudioControl
        -SettingsPanelControl _settingsPanel
        +ApplyTheme(palette) void
    }

    RibbonForm <|-- BaseStudioForm
    IStudioThemeAware <|.. BaseStudioForm
    BaseStudioForm <|-- MainStudioRibbonForm

    class SoundboardPanelControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }
    class LiveMixerPanelControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }
    class LibraryGridControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }
    class AiStudioControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }
    class AnalyticsDashboardControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }
    class SettingsPanelControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }
    class StudioVuMeterControl {
        <<sealed>>
        +ApplyTheme(palette) void
    }

    XtraUserControl <|-- SoundboardPanelControl
    XtraUserControl <|-- LiveMixerPanelControl
    XtraUserControl <|-- LibraryGridControl
    XtraUserControl <|-- AiStudioControl
    XtraUserControl <|-- AnalyticsDashboardControl
    XtraUserControl <|-- SettingsPanelControl
    XtraUserControl <|-- StudioVuMeterControl

    IStudioThemeAware <|.. SoundboardPanelControl
    IStudioThemeAware <|.. LiveMixerPanelControl
    IStudioThemeAware <|.. LibraryGridControl
    IStudioThemeAware <|.. AiStudioControl
    IStudioThemeAware <|.. AnalyticsDashboardControl
    IStudioThemeAware <|.. SettingsPanelControl
    IStudioThemeAware <|.. StudioVuMeterControl

    MainStudioRibbonForm *-- SoundboardPanelControl
    MainStudioRibbonForm *-- LiveMixerPanelControl
    MainStudioRibbonForm *-- LibraryGridControl
    MainStudioRibbonForm *-- AiStudioControl
    MainStudioRibbonForm *-- SettingsPanelControl
    LiveMixerPanelControl *-- StudioVuMeterControl

    class AudioTrackEditDialog {
        <<sealed>>
    }
    class CategoryManagerDialog {
        <<sealed>>
    }
    class SlotAssignDialog {
        <<sealed>>
    }

    XtraForm <|-- AudioTrackEditDialog
    XtraForm <|-- CategoryManagerDialog
    XtraForm <|-- SlotAssignDialog

    class StudioUsageReport {
        <<sealed>>
        -BuildReportHeader(stats) ReportHeaderBand
        -BuildDetailBand(tracks, slots) DetailBand
        -BuildPageFooter() PageFooterBand
    }

    XtraReport <|-- StudioUsageReport

    class INotificationService {
        <<interface>>
        +ShowInfo(title, message) void
        +ShowSuccess(title, message) void
        +ShowWarning(title, message) void
        +ShowError(title, message) void
    }

    class DevExpressNotificationService {
        <<sealed>>
        -AlertControl _alertControl
        +SetHostForm(hostForm) void
    }

    INotificationService <|.. DevExpressNotificationService
```

---

## 5. Katman Sorumluluk Özeti

| Katman / Proje | Hedef Framework | Temel Sorumluluklar | Öne Çıkan Bileşenler |
|---|---|---|---|
| **`MicBridge.Core`** | `net8.0` | Bağımsız domain modelleri, encapsulation kuralları, soyut arayüzler, DTO'lar, enumlar, özel hata sınıfları ve tema/geometri tokenları. | `BaseEntity`, 5 varlık, 6 özel istisna, 10 arayüz, `StudioPaletteTokens`, `StudioShapeTokens`, `StudioUserPreferences` |
| **`MicBridge.DataAccess`** | `net8.0` | EF Core 8 SQLite veritabanı bağlamı, generic/özel repository uygulaması, `UnitOfWork` koordinasyonu, başlangıç WAV sentezi ve veri tohumlama. | `AppDbContext`, `Repository<T>`, `AudioTrackRepository`, `SoundboardSlotRepository`, `CategoryRepository`, `UnitOfWork`, `DbInitializer`, `SampleAudioGenerator` |
| **`MicBridge.Business`** | `net8.0-windows` | İş kuralları, doğrulama, denetim günlüğü, NAudio gerçek zamanlı mikser/DSP zinciri ve Google Gemini REST API (+ çevrimdışı yedek) entegrasyonu. | `BaseService<T>`, 5 domain servisi, `NAudioEngineService`, `StudioDspSampleProvider`, `MeteringSampleProvider`, `LoopingAudioStream`, `GeminiAiService`, `GeminiAiFallback` |
| **`MicBridge.UI`** | `net8.0-windows` | DevExpress 26.1.6 tabanlı masaüstü kullanıcı arayüzü, `RibbonForm` + 4 ana sekme + 6 Ribbon sayfası, canlı tema yönetimi, diyaloglar ve A4 `XtraReport` raporlaması. | `BaseStudioForm`, `MainStudioRibbonForm`, 7 `XtraUserControl`, 3 `XtraForm` diyalogu, `StudioUsageReport`, `StudioThemeManager`, `DevExpressNotificationService` |
| **`MicBridge.Tests`** | `net8.0-windows` | Core kapsülleme, DataAccess SQLite kısıtları ve Business servis/AI mantığının xUnit ile otomatik birim ve entegrasyon doğrulaması (21 `[Fact]` testi). | `CoreSmokeTests` (6), `DataAccessTests` (3), `BusinessTests` (12) |
