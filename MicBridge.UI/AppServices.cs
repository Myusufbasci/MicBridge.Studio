using System.IO;
using System.Net.Http;
using System.Text.Json;
using MicBridge.Business.Ai;
using MicBridge.Business.Audio;
using MicBridge.Business.Metadata;
using MicBridge.Business.Services;
using MicBridge.Core.Entities;
using MicBridge.Core.Interfaces;
using MicBridge.DataAccess;
using MicBridge.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.UI;

/// <summary>
/// Uygulamanın bileşim kökü: veritabanı, ses motoru ve yapay zeka servisini elle (DI konteyneri olmadan) kurar.
/// Veritabanı işlemleri için her işlemde yeni bir <see cref="DataScope"/> açılır.
/// </summary>
public sealed class AppServices : IDisposable
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;
    private readonly HttpClient _http;
    // Background writes (play/stop logs) run one at a time so SQLite never sees competing writers from this app.
    private readonly SemaphoreSlim _backgroundGate = new(1, 1);

    public string DatabasePath { get; }
    public IAudioEngineService Engine { get; }
    public IAiAssistantService Ai { get; }
    public GeminiOptions GeminiOptions { get; }

    /// <summary>Arka plan kayıt işlemi başarısız olduğunda (iş parçacığı belirsiz) tetiklenir.</summary>
    public event EventHandler<Exception>? BackgroundError;

    private AppServices(string databasePath, GeminiOptions geminiOptions, IAudioEngineService engine)
    {
        DatabasePath = databasePath;
        _dbOptions = AppDbContextFactory.CreateOptions(databasePath);
        GeminiOptions = geminiOptions;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(geminiOptions.TimeoutSeconds) };
        Ai = new GeminiAiService(_http, geminiOptions);
        Engine = engine;
    }

    /// <summary>Veritabanını oluşturur/tohumlar ve tüm servisleri hazırlar.</summary>
    public static AppServices Create()
    {
        var baseDir = AppContext.BaseDirectory;
        var settingsPath = Path.Combine(baseDir, "appsettings.json");
        var dbPath = Path.Combine(baseDir, ReadDatabaseFileName(settingsPath));

        // Run on the thread pool: blocking the UI thread on an awaited EF call can deadlock on its synchronization context.
        Task.Run(async () =>
        {
            await using var ctx = new AppDbContext(AppDbContextFactory.CreateOptions(dbPath));
            await DbInitializer.InitializeAsync(ctx);
        }).GetAwaiter().GetResult();

        // No device is opened here; the main form picks the virtual cable (or the default output) explicitly.
        var engine = new NAudioEngine(openDefaultOutput: false);
        return new AppServices(dbPath, GeminiOptions.Load(settingsPath), engine);
    }

    public DataScope CreateScope() => new(_dbOptions);

    /// <summary>
    /// Arayüzü bekletmeden bir veritabanı işlemi çalıştırır; hata <see cref="BackgroundError"/> ile bildirilir.
    /// </summary>
    public void RunInBackground(Func<DataScope, Task> work)
    {
        _ = Task.Run(async () =>
        {
            await _backgroundGate.WaitAsync();
            try
            {
                await using var scope = CreateScope();
                await work(scope);
            }
            catch (Exception ex)
            {
                BackgroundError?.Invoke(this, ex);
            }
            finally
            {
                _backgroundGate.Release();
            }
        });
    }

    public void Dispose()
    {
        Engine.Dispose();
        // Give a pending log write a moment to finish before the process exits.
        if (_backgroundGate.Wait(TimeSpan.FromSeconds(2)))
            _backgroundGate.Release();
        _http.Dispose();
    }

    private static string ReadDatabaseFileName(string settingsPath)
    {
        const string fallback = "micbridge.db";
        try
        {
            if (!File.Exists(settingsPath)) return fallback;
            using var doc = JsonDocument.Parse(File.ReadAllText(settingsPath));
            if (doc.RootElement.TryGetProperty("Database", out var db) && db.ValueKind == JsonValueKind.Object
                && db.TryGetProperty("FileName", out var name) && name.ValueKind == JsonValueKind.String)
            {
                // Only the file name is honoured so the database always stays next to the executable.
                var file = Path.GetFileName(name.GetString() ?? string.Empty);
                return string.IsNullOrWhiteSpace(file) ? fallback : file;
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // A broken settings file falls back to the default database name.
        }
        return fallback;
    }
}

/// <summary>
/// Tek bir arayüz işlemi için açılan veritabanı oturumu ve bu oturuma bağlı servisler.
/// </summary>
public sealed class DataScope : IAsyncDisposable
{
    private readonly AppDbContext _context;

    public IActivityLogService ActivityLog { get; }
    public IAudioTrackService Tracks { get; }
    public ICategoryService Categories { get; }
    public ISoundboardService Soundboard { get; }
    public IVoicePresetService Presets { get; }
    public IReportService Reports { get; }

    public DataScope(DbContextOptions<AppDbContext> options)
    {
        _context = new AppDbContext(options);
        var trackRepository = new AudioTrackRepository(_context);
        var categoryRepository = new CategoryRepository(_context);

        ActivityLog = new ActivityLogService(new ActivityLogRepository(_context));
        Tracks = new AudioTrackService(trackRepository, categoryRepository, new TagRepository(_context),
            new NAudioMetadataReader(), ActivityLog);
        Categories = new CategoryService(categoryRepository, trackRepository, ActivityLog);
        Soundboard = new SoundboardService(new SoundboardSlotRepository(_context), trackRepository, ActivityLog);
        Presets = new VoicePresetService(new Repository<VoicePreset>(_context), ActivityLog);
        Reports = new ReportService(Tracks, ActivityLog);
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();
}
