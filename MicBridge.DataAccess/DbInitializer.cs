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

        await EnsureFavoriteSlotsAsync(ctx);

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

    /// <summary>
    /// Tam olarak 3 favori slot bırakır: eski sürümlerin 32 slotluk ızgarasından kalan fazla satırları siler,
    /// eksik slotları ekler ve her favoriye sabit genel kısayolunu (Ctrl+Alt+N) verir.
    /// </summary>
    private static async Task EnsureFavoriteSlotsAsync(AppDbContext ctx)
    {
        await ctx.SoundboardSlots.Where(s => s.SlotNumber > SoundboardSlot.MaxSlotNumber || s.SlotNumber < 1).ExecuteDeleteAsync();

        var existing = await ctx.SoundboardSlots.ToDictionaryAsync(s => s.SlotNumber);
        for (var n = 1; n <= SoundboardSlot.MaxSlotNumber; n++)
        {
            var hotkey = SoundboardSlot.DefaultHotkeyFor(n);
            if (!existing.TryGetValue(n, out var slot))
                ctx.SoundboardSlots.Add(new SoundboardSlot(n) { Volume = 1.0f, HotkeyChord = hotkey });
            else if (slot.HotkeyChord != hotkey)
                slot.HotkeyChord = hotkey;
        }
    }
}
