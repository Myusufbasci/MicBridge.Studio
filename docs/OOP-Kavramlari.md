# MicBridge Studio — Nesne Tabanlı Programlama (OOP) İlkeleri ve Rubrik Eşleştirmesi

Bu belge, **2. Sınıf Nesne Tabanlı Programlama (OOP) Dönem Projesi** değerlendirme rubriğindeki **OOP İlkeleri ve Kod Kalitesi (20/20 Puan)** kriterinin **MicBridge Studio** kod tabanında nasıl uygulandığını doğrulanmış `Dosya:Satır` referansları ve birebir C# kod parçacıklarıyla belgelemektedir.

---

## 1. Değerlendirici İçin Hızlı OOP Rubrik Eşleştirme Tablosu

| # | OOP Kavramı | Uygulanan Yapılar | Doğrulanmış Kod Konumu (`Dosya:Satır`) |
|---|---|---|---|
| 1 | **Sınıflar ve Nesneler** | 5 domain varlığı, 9 DTO, 3 enum, tema/tercih modelleri | `MicBridge.Core/Entities/*.cs`, `DTOs/*.cs`, `Theme/*.cs` |
| 2 | **Kapsülleme (Encapsulation)** | `private` backing field'lar, setter doğrulamaları, domain sabitleri | `Category.cs:14-82`, `AudioTrack.cs:13-148`, `SoundboardSlot.cs:20-156`, `VoicePreset.cs:11-104` |
| 3 | **Kalıtım (Inheritance)** | `BaseEntity`, `Repository<T>`, `BaseService<T>`, `MicBridgeException`, `BaseStudioForm : RibbonForm`, `XtraUserControl`, `XtraForm`, `XtraReport` | `BaseEntity.cs:9`, `Repository.cs:17`, `BaseService.cs:16`, `MicBridgeException.cs:8`, `BaseStudioForm.cs:13`, `StudioUsageReport.cs:20` |
| 4 | **Çok Biçimlilik (Polymorphism)** | `virtual/override GetSummary()`, Repository eager-loading override'ları, `IStudioThemeAware.ApplyTheme(...)`, NAudio `ISampleProvider` | `BaseEntity.cs:30`, `AudioTrackRepository.cs:23`, `SoundboardSlotRepository.cs:24`, `BaseStudioForm.cs:59`, `StudioDspSampleProvider.cs:13` |
| 5 | **Soyutlama ve Arayüzler** | `MicBridge.Core/Interfaces/` altında 10 arayüz + UI'da `IStudioThemeAware` | `IRepository.cs:13`, `IUnitOfWork.cs:11`, `IAudioEngineService.cs:14`, `IAiAssistantService.cs:13`, `IStudioThemeAware.cs:8` |
| 6 | **Generic Yapılar ve Koleksiyonlar** | `IRepository<T> where T : BaseEntity`, `BaseService<T>`, `ConcurrentDictionary`, `BindingList`, `IReadOnlyList`, `Task<T>` | `IRepository.cs:13`, `UnitOfWork.cs:17,43`, `NAudioEngineService.cs:42`, `SoundboardPanelControl.cs:45-46` |
| 7 | **İstisna Yönetimi (Exceptions)** | `MicBridgeException` hiyerarşisi (5 sealed alt sınıf) + UI `try/catch` + `AlertControl` bildirimleri | `MicBridge.Core/Exceptions/*.cs`, `AiStudioControl.cs:733-740`, `LibraryGridControl.cs:359-366`, `DevExpressNotificationService.cs:13-51` |
| 8 | **Katmanlı Mimari & DI** | 4 katman (`Core`, `DataAccess`, `Business`, `UI`) + `IServiceCollection` bağımlılık enjeksiyonu | `Program.cs:154-180`, `MicBridge.DataAccess/DependencyInjection.cs:15-32`, `MicBridge.Business/DependencyInjection.cs:17-39` |

---

## 2. Kavram Bazlı Ayrıntılı Kanıtlar ve Kod Örnekleri

### 2.1. Sınıflar ve Nesneler (Domain Modelleme)

Uygulama alanı rastgele veri taşıyıcıları yerine gerçek ses stüdyosu kavramlarıyla modellenmiştir:
- **Varlıklar:** `Category`, `AudioTrack`, `SoundboardSlot`, `VoicePreset`, `ActivityLog` (`MicBridge.Core/Entities/`).
- **Veri Aktarım Nesneleri (DTO):** `AiPresetSuggestionDto`, `AiTagSuggestionDto`, `AiSearchResultDto`, `AudioDeviceDto`, `AudioMeterReadingDto`, `SlotPlaybackStateDto`, `StudioStatisticsDto`, `CategoryStatDto`, `TopTrackStatDto`.
- **Değer/Konfigürasyon Modelleri:** `StudioPalette`, `AccentPreset`, `StudioShapeTokens`, `StudioUserPreferences` (`MicBridge.Core/Theme/`).

---

### 2.2. Kapsülleme (Encapsulation)

Tüm domain varlıkları durumlarını `private` destek alanları (*backing fields*) arkasında gizler; özellik `set` blokları geçersiz değerlerin nesne durumunu bozmasını anında engeller ve anlamlı özel istisnalar (`InvalidAudioVolumeException`, `EntityValidationException`) fırlatır.

**Örnek 1 — Ses seviyesi aralığı ve doğrulama (`MicBridge.Core/Entities/AudioTrack.cs:136-148`):**
```csharp
public float DefaultVolume
{
    get => _defaultVolume;
    set
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0.0f || value > 1.0f)
        {
            throw new InvalidAudioVolumeException(value);
        }

        _defaultVolume = value;
    }
}
```

**Örnek 2 — DSP parametre aralığı doğrulaması (`MicBridge.Core/Entities/VoicePreset.cs:55-65, 93-104`):**
```csharp
public float PitchShiftSemitones
{
    get => _pitchShiftSemitones;
    set => _pitchShiftSemitones = ValidateRange(value, -12.0f, 12.0f, nameof(PitchShiftSemitones));
}

public float GateThresholdDb
{
    get => _gateThresholdDb;
    set => _gateThresholdDb = ValidateRange(value, -90.0f, 0.0f, nameof(GateThresholdDb));
}

private static float ValidateRange(float value, float min, float max, string propertyName)
{
    if (float.IsNaN(value) || float.IsInfinity(value) || value < min || value > max)
    {
        throw new EntityValidationException(
            nameof(VoicePreset),
            propertyName,
            $"{propertyName} must be between {min:0.#} and {max:0.#} (got {value:0.##}).");
    }

    return value;
}
```

Ek kapsülleme kontrolleri:
- `Category.cs:64-82`: `ColorHex` özelliği `^#[0-9A-Fa-f]{6}$` düzenli ifadesiyle doğrulanır.
- `SoundboardSlot.cs:27-42, 141-156`: `SlotNumber` yalnızca `1..12`, `MobileFavoriteRank` yalnızca `null` veya `1..3` değerlerini kabul eder.

---

### 2.3. Kalıtım (Inheritance)

Kod tekrarını ortadan kaldırmak ve ortak davranışları merkezileştirmek için projenin her katmanında derin ve anlamlı kalıtım hiyerarşileri kullanılmıştır:

1. **Domain Katmanı (`MicBridge.Core/Entities/BaseEntity.cs:9`):**
   - `BaseEntity` (soyut) → `Category`, `AudioTrack`, `SoundboardSlot`, `VoicePreset`, `ActivityLog`.
   - Ortak `Id`, `CreatedAt`, `UpdatedAt`, `IsActive`, `Touch()` ve `GetSummary()` sözleşmesini sağlar.
2. **Veri Erişim Katmanı (`MicBridge.DataAccess/Repositories/Repository.cs:17`):**
   - `Repository<T>` → `CategoryRepository`, `AudioTrackRepository`, `SoundboardSlotRepository`.
3. **İş Mantığı Katmanı (`MicBridge.Business/Services/BaseService.cs:16`):**
   - `BaseService<T>` (soyut) → `CategoryService`, `AudioTrackService`, `SoundboardService`, `VoicePresetService`, `ActivityLogService`.
   - Ortak `UnitOfWork`, `EnsureNotNull`, `EnsurePositiveId` ve `LogActivityAsync` yardımcılarını sunar.
4. **İstisna Katmanı (`MicBridge.Core/Exceptions/MicBridgeException.cs:8`):**
   - `Exception` → `MicBridgeException` → `EntityValidationException`, `InvalidAudioVolumeException`, `AudioFileNotFoundException`, `SlotAlreadyAssignedException`, `AiServiceUnavailableException`.
5. **DevExpress Arayüz Katmanı:**
   - `RibbonForm` → `BaseStudioForm` (`MicBridge.UI/Forms/BaseStudioForm.cs:13`) → `MainStudioRibbonForm` (`MainStudioRibbonForm.cs:37`).
   - `XtraUserControl` → 7 modüler panel (`SoundboardPanelControl`, `LiveMixerPanelControl`, `LibraryGridControl`, `AiStudioControl`, `AnalyticsDashboardControl`, `SettingsPanelControl`, `StudioVuMeterControl`).
   - `XtraForm` → 3 diyalog (`AudioTrackEditDialog`, `CategoryManagerDialog`, `SlotAssignDialog`).
   - `XtraReport` → `StudioUsageReport` (`MicBridge.UI/Reports/StudioUsageReport.cs:20`).

---

### 2.4. Çok Biçimlilik (Polymorphism)

Projede hem **kalıtım temelli (`virtual`/`override`)** hem de **arayüz temelli** çok biçimlilik aktif biçimde kullanılır:

**Örnek 1 — Domain özet sözleşmesi (`BaseEntity.cs:30-35` ve `SoundboardSlot.cs:173-178`):**
```csharp
// BaseEntity.cs:30-35
public virtual string GetSummary()
{
    return $"[{GetType().Name} #{Id}] Active={IsActive}";
}

// SoundboardSlot.cs:173-178
public override string GetSummary()
{
    var fav = MobileFavoriteShape == MobileFavoriteShape.None ? string.Empty : $", MobileFav={MobileFavoriteShape}";
    var state = IsAssigned ? DisplayLabel : "Empty";
    return $"Slot #{SlotNumber} ({HotkeyChord}): {state} [Vol={Volume:P0}{fav}]";
}
```
Aynı `GetSummary()` metodu `Category.cs:86`, `AudioTrack.cs:168`, `VoicePreset.cs:106` ve `ActivityLog.cs:42` içinde kendi domain biçimine göre ezilmiştir.

**Örnek 2 — Repository `virtual/override` ile Eager Loading (`AudioTrackRepository.cs:23-29`):**
```csharp
public override async Task<IReadOnlyList<AudioTrack>> GetAllAsync(CancellationToken cancellationToken = default)
{
    return await DbSet
        .Include(t => t.Category)
        .OrderBy(t => t.Title)
        .ToListAsync(cancellationToken);
}
```
`SoundboardSlotRepository.cs:24-31` benzer şekilde `.Include(s => s.AudioTrack).ThenInclude(t => t!.Category)` zincirini uygular; üst servisler yalnızca `IRepository<T>` arayüzünü bilir.

**Örnek 3 — Canlı tema yayılımı (`BaseStudioForm.cs:59-81` & `IStudioThemeAware.cs:8-11`):**
```csharp
protected static void ApplyThemeToChildren(Control parent, StudioPalette palette)
{
    foreach (Control child in parent.Controls)
    {
        if (child is IStudioThemeAware themeAware)
        {
            themeAware.ApplyTheme(palette);
        }
        else if (child.HasChildren)
        {
            ApplyThemeToChildren(child, palette);
        }
    }
}
```
Tema değiştiğinde `BaseStudioForm`, altındaki kontrolün somut tipini bilmeden `IStudioThemeAware.ApplyTheme(palette)` çağrısını yapar; 7 farklı DevExpress kullanıcı kontrolü kendi renk, kenarlık ve başlık stilini polimorfik olarak günceller.

**Örnek 4 — NAudio `ISampleProvider` DSP boru hattı (`StudioDspSampleProvider.cs:13`, `MeteringSampleProvider.cs:10`):**
Her ses işleme düğümü NAudio'nun `ISampleProvider` arayüzünü uygular; `NAudioEngineService` mikrofon akışını `StudioDspSampleProvider` → `MixingSampleProvider` → `VolumeSampleProvider` → `MeteringSampleProvider` şeklinde polimorfik olarak zincirler.

---

### 2.5. Soyutlama ve Arayüzler (Abstraction & Interfaces)

Üst katmanlar somut uygulamalara değil, `MicBridge.Core/Interfaces/` altında tanımlı 10 çekirdek arayüze ve UI katmanındaki `IStudioThemeAware` arayüzüne bağımlıdır:

| Arayüz | Dosya & Satır | Soyutladığı Sorumluluk |
|---|---|---|
| `IRepository<T>` | `MicBridge.Core/Interfaces/IRepository.cs:13` | Generic CRUD ve LINQ sorgu sözleşmesi (11 metot) |
| `IUnitOfWork` | `MicBridge.Core/Interfaces/IUnitOfWork.cs:11` | Tek `AppDbContext` üzerinde atomik kayıt ve repository erişimi |
| `ICategoryService` | `MicBridge.Core/Interfaces/ICategoryService.cs:11` | Kategori yönetimi iş kuralları |
| `IAudioTrackService` | `MicBridge.Core/Interfaces/IAudioTrackService.cs:12` | Ses kütüphanesi CRUD, istatistik ve dosya doğrulama |
| `ISoundboardService` | `MicBridge.Core/Interfaces/ISoundboardService.cs:11` | 12 slot atama, temizleme, oynatma ve mobil favori yönetimi |
| `IVoicePresetService` | `MicBridge.Core/Interfaces/IVoicePresetService.cs:11` | Ses DSP profillerinin yönetimi |
| `IActivityLogService` | `MicBridge.Core/Interfaces/IActivityLogService.cs:13` | Denetim günlüğü sorgulama ve raporlama |
| `IAudioEngineService` | `MicBridge.Core/Interfaces/IAudioEngineService.cs:14` | Donanım/NAudio mikser, mikrofon DSP ve 25 Hz telemetri |
| `IAiAssistantService` | `MicBridge.Core/Interfaces/IAiAssistantService.cs:13` | Gemini AI preset üretimi, akıllı etiketleme ve anlamsal arama |
| `INotificationService` | `MicBridge.Core/Interfaces/INotificationService.cs:6` | Kullanıcı dostu bildirim arayüzü (DevExpress `AlertControl`) |
| `IStudioThemeAware` | `MicBridge.UI/Theme/IStudioThemeAware.cs:8` | Form ve kontrollerde dinamik tema güncelleme sözleşmesi |

---

### 2.6. Generic Yapılar ve Koleksiyonlar

Tip güvenliği (*type safety*) ve yeniden kullanılabilirlik için kısıtlı generic tipler (`where T : BaseEntity`) ve iş parçacığı güvenli / veri bağlama uyumlu koleksiyonlar kullanılmıştır:

- **Generic Arayüz ve Sınıflar:**
  - `public interface IRepository<T> where T : BaseEntity` (`IRepository.cs:13`)
  - `public class Repository<T> : IRepository<T> where T : BaseEntity` (`Repository.cs:17`)
  - `public abstract class BaseService<T> where T : BaseEntity` (`BaseService.cs:16`)
  - `protected static TEntity EnsureNotNull<TEntity>(...) where TEntity : class` (`BaseService.cs:44-48`)
- **Koleksiyonlar:**
  - `ConcurrentDictionary<Type, object>` (`UnitOfWork.cs:17`) — thread-safe repository önbelleği.
  - `ConcurrentDictionary<int, SlotVoiceHandle>` (`NAudioEngineService.cs:42`) — eşzamanlı çalan soundboard ses kanallarının yönetimi.
  - `BindingList<SoundboardPadViewModel>` & `Dictionary<int, SoundboardPadViewModel>` (`SoundboardPanelControl.cs:45-46`) ve `BindingList<TrackRowViewModel>` (`LibraryGridControl.cs:278`) — DevExpress `TileControl` ve `GridControl` canlı veri bağlama.
  - `IReadOnlyList<T>` ve `Task<T>` — tüm servis sözleşmelerinde değiştirilemez koleksiyon ve asenkron dönüş tipleri.

**Örnek — Generic Repository önbellekleme (`MicBridge.DataAccess/Repositories/UnitOfWork.cs:43-46`):**
```csharp
public IRepository<T> Repository<T>() where T : BaseEntity
{
    return (IRepository<T>)_repositories.GetOrAdd(typeof(T), _ => new Repository<T>(_context));
}
```

---

### 2.7. İstisna Yönetimi (Custom Exceptions & Güvenli Hata Yakalama)

Uygulama genelinde ham `Exception` fırlatmak yerine `ErrorCode` ve bağlam bilgisi taşıyan 6 sınıflık özel bir istisna hiyerarşisi tanımlanmıştır (`MicBridge.Core/Exceptions/`):

| İstisna Sınıfı | Hata Kodu (`ErrorCode`) | Ek Özellikler | Fırlatıldığı Senaryo |
|---|---|---|---|
| `MicBridgeException` | `"MICBRIDGE_ERROR"` | `ErrorCode` | Tüm domain hatalarının taban sınıfı (`MicBridgeException.cs:8`) |
| `EntityValidationException` | `"ENTITY_VALIDATION_ERROR"` | `EntityName`, `PropertyName` | Varlık kural/aralık ihlali (`EntityValidationException.cs:6`) |
| `InvalidAudioVolumeException` | `"INVALID_AUDIO_VOLUME"` | `AttemptedVolume` | `[0.0, 1.0]` dışı ses seviyesi (`InvalidAudioVolumeException.cs:6`) |
| `AudioFileNotFoundException` | `"AUDIO_FILE_NOT_FOUND"` | `FilePath` | Diskte bulunamayan ses dosyası (`AudioFileNotFoundException.cs:8`) |
| `SlotAlreadyAssignedException` | `"SLOT_ALREADY_ASSIGNED"` | `SlotNumber`, `ExistingAudioTrackId` | Dolu slota izinsiz üzerine yazma (`SlotAlreadyAssignedException.cs:6`) |
| `AiServiceUnavailableException` | `"AI_SERVICE_UNAVAILABLE"` | `StatusCode` | Gemini API anahtar eksikliği, ağ veya JSON hatası (`AiServiceUnavailableException.cs:8`) |

UI katmanı bu istisnaları yakalayıp `DevExpressNotificationService` (`AlertControl` toast bildirimi) aracılığıyla kullanıcıya Türkçe ve anlaşılır biçimde sunar; uygulama çökmez.

**Örnek — UI katmanında özel istisna yakalama (`MicBridge.UI/Controls/AiStudioControl.cs:733-740`):**
```csharp
catch (AiServiceUnavailableException ex)
{
    _notifications.ShowWarning("Gemini API Hatası", ex.Message);
}
catch (Exception ex)
{
    _notifications.ShowError("Preset Üretme Hatası", ex.Message);
}
```

**Örnek — Kütüphane CRUD işleminde `MicBridgeException` yakalama (`MicBridge.UI/Controls/LibraryGridControl.cs:359-366`):**
```csharp
catch (MicBridgeException ex)
{
    _notifications.ShowWarning("Ses Eklenemedi", ex.Message);
}
catch (Exception ex)
{
    _notifications.ShowError("Ses Ekleme Hatası", ex.Message);
}
```

---

### 2.8. Katmanlı Mimari ve Dependency Injection (Bağımlılık Enjeksiyonu)

Tüm servisler, veritabanı bağlamı, ses motoru ve yapay zeka istemcisi `Microsoft.Extensions.DependencyInjection` üzerinden kaydedilir ve kurucu enjeksiyon (*Constructor Injection*) ile tüketilir. Böylece `MicBridge.UI` doğrudan `AppDbContext` veya `HttpClient` oluşturmaz; test edilebilir, gevşek bağlı (*loosely coupled*) bir yapı elde edilir.

**Örnek — Kompozisyon kökü (`MicBridge.UI/Program.cs:155-162`):**
```csharp
var services = new ServiceCollection();
services.AddSingleton<IConfiguration>(configuration);
services.AddMicBridgeDataAccess(dbPath);
services.AddMicBridgeBusiness();

services.AddSingleton<DevExpressNotificationService>();
services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<DevExpressNotificationService>());
```

Katman kayıt metotları:
- `MicBridge.DataAccess/DependencyInjection.cs:15-32`: `AddDbContext<AppDbContext>(UseSqlite)` + `AddScoped<IUnitOfWork, UnitOfWork>()`.
- `MicBridge.Business/DependencyInjection.cs:17-39`: 5 scoped domain servisi (`ICategoryService`, `IAudioTrackService`, `ISoundboardService`, `IVoicePresetService`, `IActivityLogService`), singleton `IAudioEngineService` (`NAudioEngineService`) ve singleton `IAiAssistantService` (`GeminiAiService`).
