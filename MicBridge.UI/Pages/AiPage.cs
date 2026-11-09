using MicBridge.Core.Entities;
using MicBridge.UI.Controls;
using MicBridge.UI.Forms;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>"AI Asistanı" sayfası: Gemini ile ses efekti üretimi, doğal dille ses arama ve etiket önerisi.</summary>
public sealed class AiPage : StudioPage
{
    private sealed record Feature(string Title, string Line, StudioButton Button);

    private readonly List<Feature> _features = new();
    private readonly Func<AudioTrack, Task> _suggestTags;

    /// <param name="suggestTags">Kütüphane sayfasının etiket önerisi akışı (aynı pencere ve kurallar).</param>
    public AiPage(StudioController controller, Func<AudioTrack, Task> suggestTags) : base(controller, "AI Asistanı")
    {
        _suggestTags = suggestTags;
        Subtitle = $"Google Gemini · {controller.Services.GeminiOptions.Model}";
        Add("Akıllı preset üret", "İstediğiniz sesi tarif edin; perde, gürültü kapısı ve EQ ayarları üretilsin.", "Üret", GenerateAsync);
        Add("Doğal dille ses bul", "\"Kazanınca çalacak coşkulu bir şey\" gibi tarif edin; kütüphaneden en uygun ses seçilsin.", "Ara", FindAsync);
        Add("Etiket ve kategori öner", "Bir ses seçin; adından kategori ve etiket önerilsin.", "Ses seç", SuggestAsync);
    }

    private void Add(string title, string line, string action, Func<Task> run)
    {
        var button = new StudioButton { Text = action, IconName = "spark", CanvasColor = StudioTheme.Surface }.FitWidth();
        button.Click += async (_, _) => await run();
        _features.Add(new Feature(title, line, button));
        Controls.Add(button);
    }

    protected override void LayoutPage()
    {
        int y = Top0;
        foreach (var f in _features)
        {
            f.Button.Location = new Point(Width - PadRight - 16 - f.Button.Width, y + 20);
            y += 72 + 12;
        }
    }

    private int Top0 => Controller.Services.GeminiOptions.HasUsableKey ? ContentTop : ContentTop + 28;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        if (!Controller.Services.GeminiOptions.HasUsableKey)
            StudioTheme.DrawText(g, AiUi.MissingKeyHint, StudioTheme.Sans(12), StudioTheme.Amber, new Rectangle(PadLeft, ContentTop, Width - PadLeft - PadRight, 18));

        int y = Top0;
        foreach (var f in _features)
        {
            var card = new Rectangle(PadLeft, y, Width - PadLeft - PadRight, 72);
            StudioTheme.FillBox(g, card, StudioTheme.Surface, StudioTheme.Border, StudioTheme.Radius);
            StudioTheme.DrawText(g, f.Title, StudioTheme.Sans(13, semibold: true), StudioTheme.Text, new Rectangle(card.X + 16, card.Y + 16, card.Width - 200, 20));
            StudioTheme.DrawText(g, f.Line, StudioTheme.Sans(12), StudioTheme.TextMuted, new Rectangle(card.X + 16, card.Y + 38, card.Width - 200, 18));
            y += 72 + 12;
        }
    }

    private Task GenerateAsync() => RunSafeAsync(async () =>
    {
        using var dialog = new AiPresetPromptDialog(Controller.Services);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.AppliedPreset is not { } preset) return;
        if (dialog.Saved)
        {
            await Controller.ReloadPresetsAsync();
            preset = Controller.Presets.FirstOrDefault(p => p.Id == preset.Id) ?? preset;
        }

        Controller.ApplyPreset(preset);
    });

    private Task FindAsync() => RunSafeAsync(async () =>
    {
        if (Controller.Tracks.Count == 0)
        {
            Host.ShowInfo("Kütüphanede henüz ses yok. Önce Kütüphane sayfasından ses ekleyin.");
            return;
        }

        var favorites = Enumerable.Range(1, SoundboardSlot.MaxSlotNumber)
            .Select(Controller.GetFavorite).OfType<SoundboardSlot>().ToList();
        using var dialog = new SemanticSearchDialog(Controller.Services, Controller.Tracks, favorites);
        if (dialog.ShowDialog(this) != DialogResult.Yes || dialog.TrackToAssign is not { } track) return;

        using var picker = new SlotNumberDialog(track.Title,
            n => Controller.GetFavorite(n) is { IsAssigned: true } s ? s.AudioTrack?.Title ?? $"Ses #{s.AudioTrackId}" : null);
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        await Controller.AssignFavoriteAsync(picker.SlotNumber, track.Id);
    });

    private Task SuggestAsync() => RunSafeAsync(async () =>
    {
        if (Controller.Tracks.Count == 0)
        {
            Host.ShowInfo("Kütüphanede henüz ses yok. Önce Kütüphane sayfasından ses ekleyin.");
            return;
        }

        using var picker = new TrackPickerDialog(0, Controller.Tracks, null, "Öner") { Text = "Etiket Önerisi — Ses Seç" };
        if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedTrackId is not int id) return;
        if (Controller.Tracks.FirstOrDefault(t => t.Id == id) is { } track)
            await _suggestTags(track);
    });
}
