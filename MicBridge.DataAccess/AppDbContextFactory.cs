using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MicBridge.DataAccess;

/// <summary>
/// EF Core araçları (migration) için tasarım zamanı fabrikası; çalışma zamanında seçenek üretmek için de kullanılır.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => new(CreateOptions("micbridge.db"));

    public static DbContextOptions<AppDbContext> CreateOptions(string dbPath) =>
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={dbPath}").Options;
}
