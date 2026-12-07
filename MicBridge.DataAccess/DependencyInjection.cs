using System;
using MicBridge.Core.Interfaces;
using MicBridge.DataAccess.Data;
using MicBridge.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MicBridge.DataAccess;

/// <summary>
/// Dependency injection registration extensions for the <c>MicBridge.DataAccess</c> layer.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddMicBridgeDataAccess(
        this IServiceCollection services,
        string databasePath)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException("Database path cannot be empty.", nameof(databasePath));
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
