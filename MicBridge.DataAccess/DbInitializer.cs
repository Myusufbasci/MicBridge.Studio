using MicBridge.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MicBridge.DataAccess;

/// <summary>
/// Veritabanını oluşturur (migration) ve ilk çalıştırmada varsayılan verileri tohumlar.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext ctx)
    {
        await ctx.Database.MigrateAsync();

        if (!await ctx.Categories.AnyAsync())
        {
            ctx.Categories.AddRange(
                new Category("Oyun Efektleri", "Oyunlardan ve aksiyon sahnelerinden efekt sesleri.", "gamepad"),
                new Category("Reaksiyonlar", "Alkış, kahkaha, şaşkınlık gibi tepki sesleri.", "emoji"),
                new Category("Enstrümantal", "Fon müziği ve enstrümantal parçalar.", "music"),
                new Category("Komik", "Eğlenceli ve komik ses efektleri.", "smile"));
        }

        if (!await ctx.SoundboardSlots.AnyAsync())
        {
            for (var n = 1; n <= 32; n++)
                ctx.SoundboardSlots.Add(new SoundboardSlot(n) { Volume = 1.0f });
        }

        if (!await ctx.VoicePresets.AnyAsync())
        {
            ctx.VoicePresets.AddRange(
                new VoicePreset("Doğal Ses") { Description = "İşlem uygulanmaz, mikrofon sesi olduğu gibi geçer." },
                new VoicePreset("Radyo Spikeri")
                {
                    PitchShiftSemitones = -1, GateThresholdDb = -45, EqLowGainDb = 4, EqMidGainDb = 3, EqHighGainDb = 2,
                    LimiterThresholdDb = -2, Description = "Sıcak, dolgun ve net bir spiker sesi."
                },
                new VoicePreset("Robot")
                {
                    PitchShiftSemitones = -3, GateThresholdDb = -40, EqLowGainDb = -4, EqMidGainDb = 6, EqHighGainDb = 4,
                    LimiterThresholdDb = -3, Description = "Metalik robot sesi."
                },
                new VoicePreset("Canavar")
                {
                    PitchShiftSemitones = -8, GateThresholdDb = -50, EqLowGainDb = 9, EqMidGainDb = -2, EqHighGainDb = -6,
                    LimiterThresholdDb = -3, Description = "Derin ve boğuk canavar sesi."
                });
        }

        if (!await ctx.Tags.AnyAsync())
        {
            foreach (var name in new[] { "laser", "retro", "scifi", "alkış", "kahkaha", "müzik", "patlama", "komik" })
                ctx.Tags.Add(new Tag(name));
        }

        await ctx.SaveChangesAsync();
    }
}
