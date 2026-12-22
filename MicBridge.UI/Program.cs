using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using MicBridge.Business;
using MicBridge.Core.Enums;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.DataAccess;
using MicBridge.DataAccess.Data;
using MicBridge.DataAccess.Seed;
using MicBridge.UI.Forms;
using MicBridge.UI.Localization;
using MicBridge.UI.Services;
using MicBridge.UI.Theme;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MicBridge.UI;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        ApplicationConfiguration.Initialize();

        try
        {
            WindowsFormsSettings.ForceDirectXPaint();
        }
        catch
        {
            // Fall back to GDI+ smoothly on environments without DirectX hardware support.
        }

        WindowsFormsSettings.SetDPIAware();

        var smokeCaptureDir = ParseSmokeCaptureArgument(args);
        var appDataRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MicBridgeStudio");
        Directory.CreateDirectory(appDataRoot);

        void LogFatal(string source, Exception? ex)
        {
            var text = $"[{DateTime.Now:O}] {source}: {ex}\r\n";
            try
            {
                File.AppendAllText(Path.Combine(appDataRoot, "error.log"), text);
                if (!string.IsNullOrWhiteSpace(smokeCaptureDir))
                {
                    Directory.CreateDirectory(smokeCaptureDir);
                    File.AppendAllText(Path.Combine(smokeCaptureDir, "error.log"), text);
                }
            }
            catch
            {
                // Ignore log write failure.
            }
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            LogFatal("UIThread", e.Exception);
            if (!string.IsNullOrWhiteSpace(smokeCaptureDir))
            {
                Environment.ExitCode = 1;
                Application.Exit();
            }
            else
            {
                StudioThemeManager.ShowMessageBox(null, e.Exception.Message, StudioLocalizationManager.T("app.error_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogFatal("AppDomain", e.ExceptionObject as Exception);

        try
        {
            RunStudio(appDataRoot, smokeCaptureDir);
        }
        catch (Exception ex)
        {
            LogFatal("Main", ex);
            Environment.ExitCode = 1;
            if (string.IsNullOrWhiteSpace(smokeCaptureDir))
            {
                StudioThemeManager.ShowMessageBox(null, ex.ToString(), StudioLocalizationManager.T("app.startup_error_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private static void RunStudio(string appDataRoot, string? smokeCaptureDir)
    {
        var envOverrides = new System.Collections.Generic.Dictionary<string, string?>();
        var envApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
            ?? Environment.GetEnvironmentVariable("MICBRIDGE_GEMINI__APIKEY");
        if (!string.IsNullOrWhiteSpace(envApiKey))
        {
            envOverrides["Gemini:ApiKey"] = envApiKey;
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: false)
            .AddJsonFile(Path.Combine(appDataRoot, "appsettings.local.json"), optional: true, reloadOnChange: false)
            .AddInMemoryCollection(envOverrides)
            .Build();

        var dbFileName = configuration["Database:FileName"];
        if (string.IsNullOrWhiteSpace(dbFileName))
        {
            dbFileName = "micbridge.db";
        }

        var dbPath = Path.IsPathRooted(dbFileName)
            ? dbFileName
            : Path.Combine(appDataRoot, dbFileName);

        var samplesDir = Path.Combine(appDataRoot, "Samples");

        // Load persisted user preferences (theme mode, preset accent, mic mute/unmute cue sounds)
        var settingsPath = Path.Combine(appDataRoot, "studio-settings.json");
        var hasSavedPreferences = File.Exists(settingsPath);
        var preferences = StudioUserPreferences.Load(settingsPath);

        if (!hasSavedPreferences)
        {
            var defaultThemeSetting = configuration["Studio:DefaultTheme"];
            if (Enum.TryParse<StudioThemeMode>(defaultThemeSetting, ignoreCase: true, out var configuredMode) &&
                Enum.IsDefined(typeof(StudioThemeMode), configuredMode))
            {
                preferences.ThemeMode = configuredMode;
            }
            else if (string.Equals(defaultThemeSetting, "Light", StringComparison.OrdinalIgnoreCase))
            {
                preferences.ThemeMode = StudioThemeMode.WarmCream;
            }
        }

        // Initialize UI localization and DevExpress WXI custom SvgPalette before constructing forms
        if (!string.IsNullOrWhiteSpace(smokeCaptureDir))
        {
            StudioLocalizationManager.ApplyLanguage("tr");
            StudioThemeManager.ApplyTheme(StudioThemeMode.Dark, StudioPaletteTokens.DefaultAccentHex);
        }
        else
        {
            StudioLocalizationManager.ApplyLanguage(preferences.LanguageCode);
            StudioThemeManager.ApplyTheme(preferences.ThemeMode, preferences.AccentHex);
        }

        // Configure Dependency Injection
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddMicBridgeDataAccess(dbPath);
        services.AddMicBridgeBusiness();

        services.AddSingleton<DevExpressNotificationService>();
        services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<DevExpressNotificationService>());

        using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var sp = scope.ServiceProvider;

        // Ensure SQLite schema + starter WAV samples + seed data exist before opening the UI
        var dbContext = sp.GetRequiredService<AppDbContext>();
        Task.Run(() => DbInitializer.InitializeAsync(dbContext, samplesDir)).GetAwaiter().GetResult();

        using var mainForm = new MainStudioRibbonForm(
            sp.GetRequiredService<ISoundboardService>(),
            sp.GetRequiredService<IAudioTrackService>(),
            sp.GetRequiredService<ICategoryService>(),
            sp.GetRequiredService<IVoicePresetService>(),
            sp.GetRequiredService<IAudioEngineService>(),
            sp.GetRequiredService<IAiAssistantService>(),
            sp.GetRequiredService<DevExpressNotificationService>(),
            preferences,
            smokeCaptureDir);

        Application.Run(mainForm);
    }

    private static string? ParseSmokeCaptureArgument(string[] args)
    {
        const string prefix = "--smoke-capture=";
        foreach (var arg in args)
        {
            if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var path = arg[prefix.Length..].Trim().Trim('"');
                return string.IsNullOrWhiteSpace(path) ? null : path;
            }
        }

        var idx = Array.FindIndex(args, a => string.Equals(a, "--smoke-capture", StringComparison.OrdinalIgnoreCase));
        if (idx >= 0 && idx + 1 < args.Length)
        {
            var path = args[idx + 1].Trim().Trim('"');
            return string.IsNullOrWhiteSpace(path) ? null : path;
        }

        return null;
    }
}
