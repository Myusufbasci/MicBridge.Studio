using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>"AI Asistanı" sekmesi: akıllı preset üretimi, doğal dille ses arama, etiket önerisi ve ses presetleri yönetimi.</summary>
public partial class MainStudioRibbonForm
{
    private void BuildAiPage()
    {
        var generate = LibraryButton("Akıllı Preset Üret", "svgimages/xaf/action_new.svg", GeneratePresetAsync);
        var find = LibraryButton("Doğal Dil ile Ses Bul", "svgimages/actions/open2.svg", FindSoundAsync);
        var tags = LibraryButton("Etiket Öner", "svgimages/xaf/action_edit.svg", SuggestTagsForSelectedAsync);
        var presets = LibraryButton("Ses Presetleri", "svgimages/richedit/inserttable.svg", ManagePresetsAsync);

        var assistant = new RibbonPageGroup("Yapay Zeka (Gemini)");
        assistant.ItemLinks.AddRange(new BarItem[] { generate, find, tags });
        var effects = new RibbonPageGroup("Ses Efektleri");
        effects.ItemLinks.Add(presets);
        pageAi.Groups.AddRange(new[] { assistant, effects });

        // "Etiket Öner" works on the library selection, so this tab shows the library grid.
        ribbonControl.SelectedPageChanged += async (_, _) =>
        {
            if (ribbonControl.SelectedPage != pageAi) return;
            _frame.SelectedPage = _libraryView;
            await RefreshLibraryAsync();
        };
    }

    private Task GeneratePresetAsync() => RunSafeAsync(async () =>
    {
        using var dialog = new AiPresetPromptDialog(_services);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.AppliedPreset is not { } preset) return;

        if (dialog.Saved)
        {
            await ReloadPresetsAsync(preset.Id);
            return;
        }

        // An unsaved preset is not in the list, so the combo shows "no effect" while the engine runs it.
        SelectPresetItem(_presetRepo.Items.Cast<PresetItem>().First(i => i.Preset == null));
        _statusPreset.Caption = $"Efekt: {preset.PresetName} (kaydedilmedi)";
    });

    private Task FindSoundAsync() => RunSafeAsync(async () =>
    {
        List<AudioTrack> tracks;
        await using (var scope = _services.CreateScope())
            tracks = await scope.Tracks.SearchAsync(string.Empty);
        if (tracks.Count == 0)
        {
            ShowInfo("Kütüphanede henüz ses yok. Önce Kütüphane sekmesinden ses ekleyin.");
            return;
        }

        using var dialog = new SemanticSearchDialog(_services, tracks, _soundboard.Slots.ToList());
        if (dialog.ShowDialog(this) == DialogResult.Yes && dialog.TrackToAssign is { } track)
            await AssignTrackToSlotAsync(track);
    });

    private Task SuggestTagsForSelectedAsync() => RunSafeAsync(async () =>
    {
        if (_library.SelectedTrack is not { } selected)
        {
            ShowInfo("Önce Kütüphane sekmesinden bir ses seçin.");
            return;
        }

        List<Category> categories;
        await using (var scope = _services.CreateScope())
            categories = await scope.Categories.GetAllAsync();

        var suggestion = await _services.Ai.SuggestTagsAsync(selected.Title, categories.Select(c => c.Name).ToList());
        LogAiPrompt("AI etiket önerisi istendi.", selected.Title);

        using var dialog = new TagSuggestionDialog(selected.Title, selected.Category?.Name, suggestion);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await using (var scope = _services.CreateScope())
        {
            var track = await scope.Tracks.GetByIdAsync(selected.Id) ?? throw new EntityNotFoundException(nameof(AudioTrack), selected.Id);
            var newCategory = dialog.ChangeCategory
                ? categories.FirstOrDefault(c => string.Equals(c.Name, suggestion.CategoryName, StringComparison.OrdinalIgnoreCase))
                : null;
            if (newCategory != null)
            {
                track.CategoryId = newCategory.Id;
                await scope.Tracks.UpdateAsync(track);
            }

            // Suggestions are added to the existing tags, never replace them.
            var merged = selected.Tags.Select(t => t.Name).Concat(dialog.Tags).Distinct().ToList();
            await scope.Tracks.SetTagsAsync(track.Id, merged);
        }

        await LoadLibraryAsync();
    });

    /// <summary>İçe aktarılan sese AI etiketlerini ekler; eklenen etiket sayısını döndürür. AI hatası çağırana fırlar.</summary>
    private async Task<int> AutoTagAsync(AudioTrack track, IReadOnlyList<string> categoryNames)
    {
        var suggestion = await _services.Ai.SuggestTagsAsync(track.Title, categoryNames);
        LogAiPrompt("AI etiket önerisi istendi.", track.Title);
        if (suggestion.Tags.Count == 0) return 0;

        await using var scope = _services.CreateScope();
        await scope.Tracks.SetTagsAsync(track.Id, suggestion.Tags);
        return suggestion.Tags.Count;
    }

    private Task ManagePresetsAsync() => RunSafeAsync(async () =>
    {
        using var form = new VoicePresetManagementForm(_services);
        form.ShowDialog(this);
        if (form.Changed || form.AppliedPreset != null)
            await ReloadPresetsAsync(form.AppliedPreset?.Id);
    });

    private void LogAiPrompt(string description, string details) =>
        _services.RunInBackground(s => s.ActivityLog.LogAsync(ActivityType.AiPrompt, description, details));

    /// <summary>
    /// Efekt listesini veritabanından yeniler. <paramref name="selectId"/> verilirse o efekt, verilmezse şu an seçili olan
    /// efekt (silindiyse "efekt yok") seçilir ve motora uygulanır.
    /// </summary>
    private async Task ReloadPresetsAsync(int? selectId)
    {
        int? keep = selectId ?? (_presetItem.EditValue as PresetItem)?.Preset?.Id;
        await LoadPresetsAsync();
        if (keep == null) return;

        var item = _presetRepo.Items.Cast<PresetItem>().FirstOrDefault(i => i.Preset?.Id == keep)
                   ?? _presetRepo.Items.Cast<PresetItem>().First(i => i.Preset == null);
        SelectPresetItem(item);
        _engine.ApplyVoicePreset(item.Preset);
    }

    /// <summary>Combodaki seçimi değiştirir ve durum çubuğunu günceller; motoru ayrıca çağıran uygular.</summary>
    private void SelectPresetItem(PresetItem item)
    {
        _loadingCombos = true;
        try
        {
            _presetItem.EditValue = item;
        }
        finally
        {
            _loadingCombos = false;
        }

        _statusPreset.Caption = $"Efekt: {item}";
    }
}
