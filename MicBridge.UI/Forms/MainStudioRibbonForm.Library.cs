using System.IO;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Controls;

namespace MicBridge.UI.Forms;

/// <summary>"Kütüphane" sekmesi: ses kütüphanesi ve kategoriler üzerinde tam CRUD, slota atama ve Excel dışa aktarma.</summary>
public partial class MainStudioRibbonForm
{
    private readonly LibraryGridControl _library = new() { Dock = DockStyle.Fill };
    private readonly NavigationPage _libraryView = new() { Caption = "Kütüphane" };

    private void BuildLibraryPage()
    {
        var add = LibraryButton("Ses Ekle", "svgimages/xaf/action_new.svg", ImportFilesAsync);
        var edit = LibraryButton("Düzenle", "svgimages/xaf/action_edit.svg", EditSelectedTrackAsync);
        var delete = LibraryButton("Sil", "svgimages/xaf/action_delete.svg", DeleteSelectedTrackAsync);
        var categories = LibraryButton("Kategoriler", "svgimages/richedit/inserttable.svg", ManageCategoriesAsync);
        var assign = LibraryButton("Slota Ata", "svgimages/actions/open2.svg", AssignSelectedToSlotAsync);
        var export = LibraryButton("Excel'e Aktar", "svgimages/export/exporttoxlsx.svg", ExportLibraryAsync);
        var refresh = LibraryButton("Yenile", "svgimages/xaf/action_refresh.svg", RefreshLibraryAsync);

        var sounds = new RibbonPageGroup("Ses");
        sounds.ItemLinks.AddRange(new BarItem[] { add, edit, delete });
        var organise = new RibbonPageGroup("Düzen");
        organise.ItemLinks.AddRange(new BarItem[] { categories, assign });
        var data = new RibbonPageGroup("Veri");
        data.ItemLinks.AddRange(new BarItem[] { export, refresh });
        pageLibrary.Groups.AddRange(new[] { sounds, organise, data });

        _library.EditRequested += async (_, _) => await EditSelectedTrackAsync();
        _libraryView.Controls.Add(_library);
        _frame.Pages.Add(_libraryView);

        ribbonControl.SelectedPageChanged += async (_, _) =>
        {
            if (ribbonControl.SelectedPage != pageLibrary) return;
            _frame.SelectedPage = _libraryView;
            await RefreshLibraryAsync();
        };
    }

    private BarButtonItem LibraryButton(string caption, string svgName, Func<Task> action)
    {
        var item = new BarButtonItem(ribbonControl.Manager, caption) { RibbonStyle = RibbonItemStyles.Large };
        item.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default.GetSvgImage(svgName);
        item.ItemClick += async (_, _) => await action();
        return item;
    }

    private Task RefreshLibraryAsync() => RunSafeAsync(LoadLibraryAsync);

    private async Task LoadLibraryAsync()
    {
        await using var scope = _services.CreateScope();
        _library.SetTracks(await scope.Tracks.SearchAsync(string.Empty));
    }

    private Task ImportFilesAsync() => RunSafeAsync(async () =>
    {
        List<Category> categories;
        await using (var scope = _services.CreateScope())
            categories = await scope.Categories.GetAllAsync();
        if (categories.Count == 0)
        {
            ShowInfo("Önce Kategoriler düğmesiyle en az bir kategori ekleyin.");
            return;
        }

        using var open = new XtraOpenFileDialog
        {
            Title = "Ses Ekle",
            Multiselect = true,
            Filter = "Ses dosyaları (*.wav;*.mp3;*.ogg;*.flac)|*.wav;*.mp3;*.ogg;*.flac"
        };
        if (open.ShowDialog(this) != DialogResult.OK) return;

        using var picker = new CategoryPickerDialog("Kategori Seç", categories, _services.GeminiOptions.HasUsableKey);
        if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedCategoryId is not int categoryId) return;

        bool useAi = picker.UseAiTagging;
        var categoryNames = categories.Select(c => c.Name).ToList();
        string? aiProblem = null;
        int added = 0, tagged = 0;
        var failures = new List<string>();
        foreach (var file in open.FileNames)
        {
            AudioTrack track;
            try
            {
                await using var scope = _services.CreateScope();
                track = await scope.Tracks.ImportFileAsync(file, categoryId);
                added++;
            }
            catch (MicBridgeException ex)
            {
                failures.Add($"{Path.GetFileName(file)}: {ex.UserMessage}");
                continue;
            }

            // A failing AI call must never undo or block the import; after the first failure AI tagging stops.
            if (!useAi) continue;
            try
            {
                if (await AutoTagAsync(track, categoryNames) > 0) tagged++;
            }
            catch (MicBridgeException ex)
            {
                aiProblem = ex.UserMessage;
                useAi = false;
            }
        }

        await LoadLibraryAsync();

        var aiNote = aiProblem != null
            ? $"\n\nAI etiketleme yarıda kaldı: {aiProblem}"
            : tagged > 0 ? $" {tagged} sese AI etiketleri eklendi." : string.Empty;

        if (failures.Count == 0)
        {
            var message = $"{added} ses eklendi.{aiNote}";
            if (aiProblem != null) ShowWarning(message); else ShowInfo(message);
            return;
        }

        const int maxLines = 12;
        var lines = string.Join("\n", failures.Take(maxLines));
        var more = failures.Count > maxLines ? $"\n... ve {failures.Count - maxLines} dosya daha." : string.Empty;
        ShowWarning($"{added} ses eklendi, {failures.Count} dosya eklenemedi:\n\n{lines}{more}{aiNote}");
    });

    private Task EditSelectedTrackAsync() => RunSafeAsync(async () =>
    {
        if (_library.SelectedTrack is not { } selected)
        {
            ShowInfo("Önce listeden bir ses seçin.");
            return;
        }

        List<Category> categories;
        await using (var scope = _services.CreateScope())
            categories = await scope.Categories.GetAllAsync();

        using var dialog = new AudioTrackEditForm(selected, categories, _library.KnownTags);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await using (var scope = _services.CreateScope())
        {
            var track = await scope.Tracks.GetByIdAsync(selected.Id) ?? throw new EntityNotFoundException(nameof(AudioTrack), selected.Id);
            track.Title = dialog.TrackTitle;
            track.CategoryId = dialog.CategoryId;
            await scope.Tracks.UpdateAsync(track);
            await scope.Tracks.SetTagsAsync(track.Id, dialog.Tags);
        }

        await LoadLibraryAsync();
        // Slot tiles show the track title, so slots holding this track are refreshed.
        if (_soundboard.Slots.Any(s => s.AudioTrackId == selected.Id))
            await LoadSlotsAsync();
    });

    private Task DeleteSelectedTrackAsync() => RunSafeAsync(async () =>
    {
        if (_library.SelectedTrack is not { } selected)
        {
            ShowInfo("Önce listeden bir ses seçin.");
            return;
        }

        var usedSlots = _soundboard.Slots.Where(s => s.AudioTrackId == selected.Id).Select(s => s.SlotNumber).ToList();
        var slotNote = usedSlots.Count > 0
            ? $"Bu sesi kullanan slotlar boşaltılacak: {string.Join(", ", usedSlots)}."
            : "Bu sesi kullanan soundboard slotu yok.";
        var answer = XtraMessageBox.Show(this,
            $"'{selected.Title}' kütüphaneden silinsin mi?\n\n{slotNote}\nDosya diskten silinmez. Bu işlem geri alınamaz.",
            "Ses Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        foreach (var slotNumber in usedSlots)
            _engine.StopSlot(slotNumber);

        await using (var scope = _services.CreateScope())
            await scope.Tracks.DeleteAsync(selected.Id);

        await LoadLibraryAsync();
        // The database emptied the slots; reloading them clears the engine and the soundboard tiles.
        if (usedSlots.Count > 0)
            await LoadSlotsAsync();
    });

    private Task ManageCategoriesAsync() => RunSafeAsync(async () =>
    {
        using var form = new CategoryManagementForm(_services);
        form.ShowDialog(this);
        if (form.Changed)
            await LoadLibraryAsync();
    });

    private Task AssignSelectedToSlotAsync() => RunSafeAsync(async () =>
    {
        if (_library.SelectedTrack is not { } selected)
        {
            ShowInfo("Önce listeden bir ses seçin.");
            return;
        }

        await AssignTrackToSlotAsync(selected);
    });

    /// <summary>Slot seçtirir ve verilen sesi o slota atar; dolu slotta onay ister. Hata yönetimi çağırana aittir.</summary>
    private async Task AssignTrackToSlotAsync(AudioTrack selected)
    {
        using var dialog = new SlotNumberDialog(selected.Title,
            n => _soundboard.GetSlot(n) is { IsAssigned: true } slot ? slot.AudioTrack?.Title ?? $"Ses #{slot.AudioTrackId}" : null);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        int slotNumber = dialog.SlotNumber;
        bool occupied = _soundboard.GetSlot(slotNumber) is { IsAssigned: true };
        if (occupied)
        {
            var answer = XtraMessageBox.Show(this, $"Slot {slotNumber} dolu. Mevcut ses yenisiyle değiştirilsin mi?",
                "Slota Ata", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
        }

        _engine.StopSlot(slotNumber);
        await using (var scope = _services.CreateScope())
        {
            if (occupied)
                await scope.Soundboard.ClearAsync(slotNumber);
            await scope.Soundboard.AssignAsync(slotNumber, selected.Id);
        }
        await ReloadSlotAsync(slotNumber);
        ShowInfo($"'{selected.Title}' Slot {slotNumber} içine atandı.");
    }

    private Task ExportLibraryAsync() => RunSafeAsync(() =>
    {
        using var dialog = new XtraSaveFileDialog
        {
            Title = "Excel'e Aktar",
            Filter = "Excel çalışma kitabı (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            FileName = "MicBridge_Kutuphane.xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return Task.CompletedTask;

        _library.ExportToXlsx(dialog.FileName);
        ShowInfo($"Kütüphane dışa aktarıldı:\n{dialog.FileName}");
        return Task.CompletedTask;
    });
}
