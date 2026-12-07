using System;
using System.Net.Http;
using MicBridge.Business.AI;
using MicBridge.Business.Audio;
using MicBridge.Business.Services;
using MicBridge.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MicBridge.Business;

/// <summary>
/// Dependency injection registration helpers for the MicBridge.Business layer.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddMicBridgeBusiness(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Domain CRUD & workflow services
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IAudioTrackService, AudioTrackService>();
        services.AddScoped<ISoundboardService, SoundboardService>();
        services.AddScoped<IVoicePresetService, VoicePresetService>();
        services.AddScoped<IActivityLogService, ActivityLogService>();

        // Real-time NAudio mixer & microphone DSP engine (singleton across studio lifetime)
        services.AddSingleton<IAudioEngineService, NAudioEngineService>();

        // Google Gemini AI assistant backed by shared HttpClient
        services.TryAddSingleton(_ => new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        });
        services.AddSingleton<IAiAssistantService, GeminiAiService>();

        return services;
    }
}
