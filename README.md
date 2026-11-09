# MicBridge Studio — C# & DevExpress Akıllı Ses Kartı ve Soundboard Otomasyonu

MicBridge Studio; C# .NET 8 ve DevExpress WinForms teknolojileri kullanılarak N-Katmanlı mimari ve Nesne Yönelimli Programlama (OOP) prensipleri doğrultusunda geliştirilmiş profesyonel bir akıllı ses kartı, soundboard ve ses efekti yönetim sistemidir.

Sanal ses kablosu (Virtual Audio Cable) yönlendirmesi, oyun içinden genel kısayollarla çalınan 3 favori ses, kütüphaneden tek tıkla ses çalma, gerçek zamanlı mikrofon ducking desteği, SQLite tabanlı kütüphane yönetimi, DevExpress XtraReport raporlama araçları ve Google Gemini API destekli yapay zeka özellikleri iki pencerede sunulmaktadır: görev çubuğunun üstünde duran küçük **Deck** penceresi ve yönetim için **Stüdyo** penceresi.

Geliştirici: [Ad Soyad]

---

## Özellikler

- **Deck Penceresi & 3 Favori:** Görev çubuğunun sağ üstünde yer alan 380x600 boyutundaki Deck penceresi, harici Android eşlikçi uygulamasındaki 3 buton ile birebir eşleşen 3 favori slotu barındırır. Her favori için ses kazancı (gain), döngüsel çalma (loop) ve mikrofona ducking uygulama ayarları bulunur. Favoriler oyun sırasında `Ctrl+Alt+1/2/3` kısayollarıyla tetiklenir; Deck penceresi `Ctrl+Shift+M` veya sistem tepsisi üzerinden açılır.
- **Odak Çalmayan ve Anti-Cheat Uyumlu Arayüz:** Windows `RegisterHotKey` ve `WS_EX_NOACTIVATE` / `WS_EX_TOOLWINDOW` pencere bayrakları kullanılır. Oyun içi arayüz için DLL enjeksiyonu veya grafik API kancası (DirectX/Vulkan hook) kullanılmaz; bu sayede rekabetçi oyunların anti-cheat (Easy Anti-Cheat, BattlEye, Vanguard vb.) sistemleriyle çakışma riski bulunmaz.
- **Stüdyo Yönetim Penceresi:** 1100x680 sabit boyutunda, sol AccordionControl gezinme paneli üzerinden 6 sayfaya erişim sunan ana yönetim ekranı: Kütüphane, Favoriler, Ses Efektleri, AI Asistanı, Raporlar ve Ayarlar.
- **Mat Siyah Tema & DevExpress Türetilmiş Kontroller:** `StudioTheme` sınıfı ve DevExpress "The Bezier" teması üzerine kurulu "MicBridge Matte" özel SVG paleti. DevExpress bileşenlerinden türetilen özel kontroller (`StudioButton`, `StudioSlider`, `LevelMeter`, `StudioPanel`, `FavoritePad`, `WaveformStrip`, `TrackListControl`, `TrackDetailPanel`).
- **Sanal Ses Kablosu Yönlendirmesi:** VB-Audio Virtual Cable ("CABLE Input") entegrasyonu ile mikrofon ve soundboard mikser çıkışı doğrudan Discord, OBS, Teams veya Skype gibi uygulamalara sanal mikrofon olarak aktarılır.
- **Canlı Mikrofon İşleme & Ses Efektleri:** Windows WASAPI ile düşük gecikmeli mikrofon yakalama, gürültü kapısı (Noise Gate), 3-bant parametrik EQ (Low, Mid, High), perde kaydırma (Pitch Shift), tepe sınırlayıcı (Peak Limiter) ve canlı VU metreler.
- **Akıllı Ducking:** Soundboard üzerinden bir ses veya efekt çalındığında mikrofondan gelen ses düzeyini otomatik olarak kısarak sesteki çakışmaları engeller.
- **Kapsamlı Ses Kütüphanesi (CRUD):** WAV, MP3 ve FLAC formatındaki ses dosyalarını kütüphaneye ekleme, güncelleme, silme, kategorilendirme, çoklu etiketleme (tags), tek tıkla dinleme, dalga formu önizlemesi ve Excel'e dışa aktarma.
- **DevExpress Raporlama (XtraReport):** Kütüphane envanter dökümü ve ses çalma/kullanım istatistiklerini içeren profesyonel raporlar, baskı önizleme ve PDF formatında dışa aktarma desteği.
- **Google Gemini Yapay Zeka Entegrasyonu (3 Senaryo):**
  1. *Akıllı Ses Efekti (Voice Preset) Üretimi:* Kullanıcının doğal dil talebinden (örn: "Beni eski bir askeri telsizden konuşan bir pilot gibi göster") uygun EQ, perde kaydırma ve gürültü kapısı parametrelerini otomatik türetir.
  2. *Doğal Dil ile Anlamsal Ses Arama (Semantic Search):* Kullanıcının anlamsal tarifine göre (örn: "Yarış kazandığımda arkada çalacak coşkulu bir şey") kütüphanedeki en uygun sesi bularak tek tıkla çalar.
  3. *Otomatik Kategori ve Etiket Önerisi:* Yeni eklenen ses dosyasının başlığından hareketle uygun kategori ve arama etiketlerini (#laser, #retro, #gameplay vb.) önerir.

---

## Kısayol Tuşları ve Sistem Tepsisi (Tray & Deck) Kullanımı

Uygulama arka planda kesintisiz çalışacak ve oyun esnasında dikkati dağıtmayacak şekilde tasarlanmıştır:

### Kısayol Tuşları Tablosu

| Kısayol | İşlev | Kapsam |
|---|---|---|
| `Ctrl+Shift+M` | Deck penceresini aç / gizle (toggle) | Sistem Çapı (Global) |
| `Ctrl+Alt+1` | 1. Favori sesi çal / durdur | Sistem Çapı (Global) |
| `Ctrl+Alt+2` | 2. Favori sesi çal / durdur | Sistem Çapı (Global) |
| `Ctrl+Alt+3` | 3. Favori sesi çal / durdur | Sistem Çapı (Global) |
| `Esc` | Deck penceresini tepsiye gizle | Deck Penceresi |
| `Boşluk (Space)` | Seçili parçayı çal / durdur (arama kutusu dışındayken) | Deck Kütüphane Listesi |

### Sistem Tepsisi (Tray Icon) ve Pencere Yaşam Döngüsü

- **Çift Sol Tıklama:** Tepsi simgesine çift tıklandığında Deck penceresi ekranın sağ alt köşesinde açılır veya gizlenir.
- **Sağ Tıklama:** Açılır menü üzerinden "Deck'i Aç", "Stüdyo'yu Aç" veya "Çıkış" komutları verilebilir.
- **Pencere Gizleme (Minimize to Tray):** Deck veya Stüdyo penceresi kapatıldığında uygulama sonlanmaz, sistem tepsisine gizlenir. Uygulamadan tamamen çıkmak için tepsi menüsündeki "Çıkış" seçeneği kullanılır.
- **Tek Örnek Denetimi (Single Instance):** İşletim sistemi düzeyinde adlandırılmış Mutex (`Local\MicBridgeStudio.SingleInstance`) ile uygulamanın aynı anda birden fazla örneğinin çalışması engellenir. İkinci bir çalıştırma denemesinde yeni ses motoru açılmaz, mevcut çalışan uygulamanın Deck penceresi ekrana getirilir.

---

## Ekran Görüntüleri

Uygulamanın arayüz görselleri aşağıda belirtilen konumlarda yer almaktadır:

- **Deck & Favoriler Görünümü:** `docs/screenshots/01-ana-pencere-soundboard.png`
- **Kütüphane GridControl & Arama/Gruplama:** `docs/screenshots/02-kutuphane-grid.png`
- **Gemini AI Ses Efekti (Preset) Üretim Penceresi:** `docs/screenshots/03-ai-preset-dialog.png`
- **Doğal Dil ile Anlamsal Ses Arama (Semantic Search):** `docs/screenshots/04-ai-semantic-search.png`
- **DevExpress XtraReport İstatistik ve Kütüphane Raporu:** `docs/screenshots/05-rapor-onizleme.png`

---

## Kullanılan Teknolojiler

Projede kullanılan tüm kütüphaneler ve kesin sürüm numaraları çözüm dosyalarından (`.csproj`) okunmuştur:

| Bileşen | Teknoloji / Kütüphane | Sürüm | Açıklama |
|---|---|---|---|
| **Dil & Çalışma Zamanı** | C# / .NET | C# 12 / .NET 8.0 (`net8.0-windows`) | Modern dil özellikleri, nullable reference types, implicit usings |
| **Kullanıcı Arayüzü** | DevExpress WinForms | 26.1.6 | `DevExpress.Win`, `DevExpress.Win.Dialogs`, `DevExpress.Win.Grid`, `DevExpress.Win.Navigation`, `DevExpress.Win.Reporting` |
| **Veritabanı & ORM** | SQLite + EF Core | 8.0.33 | `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` (Code-First) |
| **Ses İşleme Motoru** | NAudio | 2.2.1 | WASAPI loopback/capture, cihaz yönetimi, mikser, DSP filtreleri |
| **Yapay Zeka (AI)** | Google Gemini REST API | `gemini-2.5-flash` | `System.Net.Http.HttpClient` ve `System.Text.Json` tabanlı REST entegrasyonu |
| **Birim Test Çatısı** | xUnit | 2.9.3 | `xunit.runner.visualstudio` 2.8.2, `Microsoft.NET.Test.Sdk` 17.11.1, `coverlet.collector` 6.0.4 (150 test) |

---

## Sistem Gereksinimleri

- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit)
- **Çalışma Zamanı (Runtime):** .NET 8.0 Desktop Runtime veya .NET 8.0 SDK
- **Geliştirme Ortamı:** Visual Studio 2022 (v17.8 veya üzeri) ya da Visual Studio 2026
- **Arayüz Lisansı:** DevExpress WinForms 26.1 Deneme Sürümü ve lisans dosyası (`%AppData%\DevExpress\DevExpress_License.txt`)
- **İsteğe Bağlı Donanım/Yazılım:** VB-Audio Virtual Cable (çıkış stüdyo tarafından otomatik olarak "CABLE Input" seçilir; Discord/OBS üzerinde ise mikrofon olarak "CABLE Output" seçilmelidir)

---

## Kurulum ve Çalıştırma Adımları

### 1. Depoyu Klonlayın
```bash
git clone <depo-adresi>
cd MicBridge.Studio
```

### 2. Yapılandırma Dosyasını Hazırlayın
Uygulama ayarları için örnek yapılandırma dosyasını kopyalayın:
```bash
copy MicBridge.UI\appsettings.example.json MicBridge.UI\appsettings.json
```

Oluşturulan `MicBridge.UI\appsettings.json` dosyasını açıp Google Gemini API anahtarınızı girin:
```json
{
  "Gemini": {
    "ApiKey": "BURAYA_GEMINI_API_ANAHTARINIZI_GIRIN",
    "Model": "gemini-2.5-flash"
  },
  "Database": {
    "FileName": "micbridge.db"
  }
}
```
*(Alternatif olarak `GEMINI_API_KEY` ortam değişkenini tanımlayabilirsiniz; ortam değişkeni dosyadaki anahtarı otomatik olarak ezer.)*

### 3. Çözümü Derleyin
```bash
dotnet build MicBridge.Studio.sln
```

### 4. Testleri Çalıştırın
```bash
dotnet test MicBridge.Studio.sln
```

### 5. Uygulamayı Başlatın
```bash
dotnet run --project MicBridge.UI
```

---

## Mimari Yapı (N-Katmanlı Mimari)

Çözüm 4 ana katman ve 1 test projesinden meydana gelir:

```
MicBridge.Studio/
├── MicBridge.Core/          # Çekirdek Katman (Varlıklar, Arayüzler, DTO'lar, Numaralandırmalar, İstisnalar)
├── MicBridge.DataAccess/    # Veri Erişim Katmanı (AppDbContext, EF Core Konfigürasyonları, Migration, Repositories)
├── MicBridge.Business/      # İş Mantığı Katmanı (Servisler, NAudio Motoru & DSP Zinciri, Gemini AI Servisi)
├── MicBridge.UI/            # Sunum Katmanı (Deck ve Stüdyo Formları, sayfalar, özel kontroller, XtraReport'lar)
└── MicBridge.Tests/         # Test Katmanı (xUnit birim ve entegrasyon testleri)
```

1. **`MicBridge.Core`:** Dış bağımlılığı bulunmayan temel katmandır. `BaseEntity` hiyerarşisi, `IRepository<T>`, `IService<T>`, `IAudioEngineService`, `IAiAssistantService`, `IAudioPlayer` arayüzleri, DTO modelleri ve `MicBridgeException` temelindeki özel istisnaları barındırır.
2. **`MicBridge.DataAccess`:** Entity Framework Core Code-First yaklaşımıyla SQLite (`micbridge.db`) veritabanını yönetir. Tablo konfigürasyonları, kaskad silme kuralları, generic `Repository<T>` ve özelleşmiş veri depolarını içerir. `DbInitializer` sınıfı ilk açılışta veritabanını oluşturur ve varsayılan verileri tohumlar.
3. **`MicBridge.Business`:** İş kuralları doğrulamaları, `BaseService<T>` CRUD akışı, `NAudioEngine` gerçek zamanlı ses mikseri ve filtre zinciri (Noise Gate, 3-Band EQ, Pitch Shift, Limiter, Ducking) ile `GeminiAiService` yapay zeka entegrasyonunu yürütür.
4. **`MicBridge.UI`:** DevExpress AccordionControl, NavigationFrame, GridControl, TrackBarControl, ProgressBarControl ve XtraReport bileşenleriyle, tek bir mat siyah tema (`Theme/StudioTheme`) üzerine kurulmuş Windows Forms arayüzüdür.
5. **`MicBridge.Tests`:** Ses motoru mantığı, veri erişimi, DTO eşlemeleri, OOP polimorfizmi ve AI servis yanıtlarını doğrulayan 150 adet birim test içerir.

---

## Veritabanı Özeti

Uygulama, Entity Framework Core Code-First yaklaşımıyla yönetilen SQLite veritabanı (`micbridge.db`) üzerinde çalışır.

- **Tablolar:**
  - `Categories`: Ses parçalarının ait olduğu kategoriler (1-N ilişki).
  - `AudioTracks`: Disk üzerindeki ses dosyaları, oynatma sayıları ve teknik metaveriler.
  - `Tags`: Sesleri sınıflandırmak ve aramak için kullanılan etiketler.
  - `AudioTrackTags`: `AudioTracks` ve `Tags` arasındaki çoka-çok (N-N) ilişki tablosu.
  - `SoundboardSlots`: 3 favori slotun durumu, atanan sesler, ses seviyeleri, kısayol tuşları ve döngü bayrakları.
  - `VoicePresets`: Mikrofon ses efekt parametreleri (EQ, Pitch, Gate, Limiter).
  - `ActivityLogs`: Ses çalma, durdurma, CRUD ve yapay zeka işlemlerinin denetim günlüğü.
- **Otomatik Tohumlama (Seed Data):** Veritabanı ilk kez oluşturulduğunda varsayılan kategoriler ("Oyun Efektleri", "Reaksiyonlar", "Enstrümantal", "Komik"), 3 boş favori slot (eski sürümlerden kalan fazla slotlar açılışta silinir), hazır ses presetleri ("Doğal Ses", "Radyo Spikeri", "Robot", "Canavar") ve temel etiketler sisteme otomatik yüklenir.

---

## Güvenlik Notları

- **API Anahtarı Güvenliği:** Google Gemini API anahtarı `MicBridge.UI/appsettings.json` dosyasında tutulur ve bu dosya `.gitignore` listesinde yer aldığından asla GitHub deposuna gönderilmez.
- **Veritabanı Güvenliği:** SQLite veritabanı dosyası (`micbridge.db`), yerel çalışma zamanında oluşturulur ve `.gitignore` ile kaynak kontrolü dışındadır.
- Yalnızca yer tutucu değerler içeren `appsettings.example.json` şablon dosyası depoya dahil edilmiştir.

---

## Bilinen Sınırlar ve Durum Notları

- **OGG Formatı:** OGG Vorbis dosyalarının içe aktarılması NAudio temel paketinde yerleşik bulunmadığından desteklenmemektedir; uygulama bu durum için kullanıcıya anlaşılır bir Türkçe bilgilendirme mesajı sunar.
- **Rapor ve Menü Yerelleştirmesi:** DevExpress `XtraReport` baskı önizleme penceresi ve bazı grid bağlam menüleri DevExpress dahili kaynakları gereği İngilizce görüntülenebilmektedir. Temel butonlar ve arama panelleri Türkçeleştirilmiştir.
- **Geliştirme Ortamı Mikrofonu:** Geliştirme bilgisayarındaki fiziksel mikrofon donanımı sessizlik ürettiğinden mikrofon ses işleme zinciri çevrimdışı (offline) birim testlerle doğrulanmıştır.
- **DevExpress Deneme Sürümü Uyarısı:** DevExpress WinForms deneme lisansı sebebiyle derleme ve açılış sırasında bildirim penceresi görüntülenebilir.
- **Varsayılan AI Modeli:** `appsettings.example.json` içerisinde varsayılan model `gemini-2.5-flash` olarak yapılandırılmıştır.
- **VB-Audio Virtual Cable Eşleşmesi:** Stüdyo çıkışı sistemde "CABLE Input" varsa otomatik olarak ona bağlanır; Discord veya OBS gibi harici programlarda mikrofon aygıtı olarak "CABLE Output" seçilmelidir.
