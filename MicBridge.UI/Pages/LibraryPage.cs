using System.IO;
using DevExpress.XtraEditors;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Controls;
using MicBridge.UI.Forms;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>
/// "Kütüphane" sayfası: tam CRUD, içe aktarma (isteğe bağlı AI etiketleme), kategori süzgeci ve yönetimi,
/// favoriye atama, dinleme ve Excel'e aktarma. Sağdaki panel seçili sesin ayrıntılarını düzenler.
/// </summary>
public sealed class LibraryPage : StudioPage
{
    private readonly StudioPanel _search = new() { IconName = "search", Badge = "Ctrl+F" };
    private readonly TextEdit _searchBox;
    private readonly List<StudioButton> _tabs = new();
    private readonly StudioButton _manageCategories = new() { Kind = StudioButtonKind.Ghost, Text = "Kategoriler", IconName = "edit", Height = 28 };
    private readonly LibraryGridControl _grid = new();
    private readonly TrackDetailPanel _detail;
    private readonly System.Windows.Forms.Timer _playTimer = new() { Interval = 250 };
    private string? _category;

    public LibraryPage(StudioController controller) : base(controller, "Kütüphane")
    {
        _detail = new TrackDetailPanel(controller.GetFavorite);
        _searchBox = _search.AddTextBox("Başlık veya etiket ara");
        _searchBox.EditValueChanged += (_, _) => _grid.Search(_searchBox.Text);

        AddHeaderButton("Ses Ekle", "plus", StudioButtonKind.Accent, ImportFilesAsync);
        AddHeaderButton("Excel'e aktar", "export", StudioButtonKind.Secondary, ExportAsync);

        _manageCategories.FitWidth();
        _manageCategories.Click += async (_, _) => await ManageCategoriesAsync();
        _grid.FavoritesOf = controller.FavoritesOf;
        _grid.SelectionChanged += (_, _) => _detail.ShowTrack(_grid.SelectedTrack);
        _grid.EditRequested += async (_, _) => await EditSelectedAsync();

        _detail.CategoryChanged += async (_, id) => await UpdateSelectedAsync(t => t.CategoryId = id);
        _detail.TagsChanged += async (_, tags) => await SetTagsAsync(tags);
        _detail.SuggestTagsRequested += async (_, _) => { if (_detail.Track is { } t) await SuggestTagsAsync(t); };
        _detail.FavoriteClicked += async (_, n) => await ToggleFavoriteAsync(n);
        _detail.PlayRequested += async (_, _) =>
        {
            if (_detail.Track is not { } t) return;
            await RunSafeAsync(() => Controller.ToggleTrackAsync(t));
            _grid.RefreshBadges(); // the play count column reads the updated in-memory count
        };
        _detail.DeleteRequested += async (_, _) => await DeleteSelectedAsync();
        _playTimer.Tick += (_, _) => _detail.SetPlaying(_detail.Track is { } t && Controller.Engine.IsTrackPlaying(t.Id));

        controller.LibraryChanged += (_, _) => Bind();
        controller.FavoritesChanged += (_, _) =>
        {
            _grid.RefreshBadges();
            _detail.RefreshFavorites();
        };

        Controls.AddRange(new Control[] { _search, _manageCategories, _grid, _detail });
        VisibleChanged += (_, _) => _playTimer.Enabled = Visible;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            _searchBox.Focus();
            _searchBox.SelectAll();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    public override void OnActivated() => Bind();

    protected override void LayoutPage()
    {
        // The base constructor triggers a layout before this constructor has created the panel.
        if (_detail == null) return;
        _search.Bounds = new Rectangle(PadLeft, ContentTop, 260, 32);
        int x = _search.Right + 8;
        foreach (var tab in _tabs)
        {
            tab.Location = new Point(x, ContentTop + 2);
            // shortcut: categories that do not fit the toolbar are hidden here; they stay filterable via search.
            tab.Visible = x + tab.Width < Width - PadRight - _manageCategories.Width - 8;
            x += tab.Width + 4;
        }

        _manageCategories.Location = new Point(Width - PadRight - _manageCategories.Width, ContentTop + 2);
        int top = ContentTop + 32 + 12;
        _detail.Bounds = new Rectangle(Width - _detail.Width, top, _detail.Width, Height - top);
        _grid.Bounds = new Rectangle(PadLeft, top, _detail.Left - 16 - PadLeft, Height - top - 16);
    }

    private void Bind()
    {
        var tracks = Controller.Tracks;
        _grid.SetTracks(tracks);
        _detail.SetCategories(Controller.Categories);
        _detail.SetKnownTags(_grid.KnownTags);
        _detail.ShowTrack(_grid.SelectedTrack);

        double seconds = tracks.Sum(t => t.DurationSeconds);
        var total = TimeSpan.FromSeconds(Math.Round(seconds));
        Subtitle = $"{tracks.Count} ses · {Controller.Categories.Count} kategori · toplam {(int)total.TotalMinutes} dk {total.Seconds} sn";
        BuildTabs();
    }

    private void BuildTabs()
    {
        foreach (var tab in _tabs) Controls.Remove(tab);
        _tabs.ForEach(t => t.Dispose());
        _tabs.Clear();

        if (_category != null && Controller.Categories.All(c => c.Name != _category)) _category = null;
        AddTab("Tümü", null, Controller.Tracks.Count);
        foreach (var category in Controller.Categories)
            AddTab(category.Name, category.Name, Controller.Tracks.Count(t => t.CategoryId == category.Id));
        _grid.FilterCategory(_category);
        PerformLayout();
    }

    private void AddTab(string text, string? category, int count)
    {
        var tab = new StudioButton
        {
            Kind = StudioButtonKind.Tab, Text = text, Badge = count.ToString(), Height = 28,
            TextFont = StudioTheme.Sans(12), Selected = category == _category
        }.FitWidth();
        tab.Click += (_, _) =>
        {
            _category = category;
            foreach (var t in _tabs) t.Selected = t == tab;
            _grid.FilterCategory(category);
        };
        _tabs.Add(tab);
        Controls.Add(tab);
    }

    // ---------------------------------------------------------------- commands

    private Task ImportFilesAsync() => RunSafeAsync(async () =>
    {
        var categories = Controller.Categories;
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

        using var picker = new CategoryPickerDialog("Kategori Seç", categories, Controller.Services.GeminiOptions.HasUsableKey);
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
                await using var scope = Controller.Services.CreateScope();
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

        await Controller.ReloadLibraryAsync();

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

    private Task EditSelectedAsync() => RunSafeAsync(async () =>
    {
        if (_grid.SelectedTrack is not { } selected) return;
        using var dialog = new AudioTrackEditForm(selected, Controller.Categories, _grid.KnownTags);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await using (var scope = Controller.Services.CreateScope())
        {
            var track = await scope.Tracks.GetByIdAsync(selected.Id) ?? throw new EntityNotFoundException(nameof(AudioTrack), selected.Id);
            track.Title = dialog.TrackTitle;
            track.CategoryId = dialog.CategoryId;
            await scope.Tracks.UpdateAsync(track);
            await scope.Tracks.SetTagsAsync(track.Id, dialog.Tags);
        }

        await ReloadAfterEditAsync(selected.Id);
    });

    private Task UpdateSelectedAsync(Action<AudioTrack> change) => RunSafeAsync(async () =>
    {
        if (_detail.Track is not { } selected) return;
        await using (var scope = Controller.Services.CreateScope())
        {
            var track = await scope.Tracks.GetByIdAsync(selected.Id) ?? throw new EntityNotFoundException(nameof(AudioTrack), selected.Id);
            change(track);
            await scope.Tracks.UpdateAsync(track);
        }

        await ReloadAfterEditAsync(selected.Id);
    });

    private Task SetTagsAsync(IReadOnlyList<string> names) => RunSafeAsync(async () =>
    {
        if (_detail.Track is not { } selected) return;
        // Each name passes the Tag entity's own rule, so the message matches what the service would report.
        var tags = names.Select(n => new Tag { Name = n }.Name).Distinct().ToList();
        await using (var scope = Controller.Services.CreateScope())
            await scope.Tracks.SetTagsAsync(selected.Id, tags);
        await ReloadAfterEditAsync(selected.Id);
    });

    /// <summary>Gemini'den kategori ve etiket önerisi alır; kullanıcı onaylarsa etiketleri mevcutlara ekler.</summary>
    public Task SuggestTagsAsync(AudioTrack selected) => RunSafeAsync(async () =>
    {
        var categories = Controller.Categories;
        var suggestion = await Controller.Services.Ai.SuggestTagsAsync(selected.Title, categories.Select(c => c.Name).ToList());
        LogAiPrompt("AI etiket önerisi istendi.", selected.Title);

        using var dialog = new TagSuggestionDialog(selected.Title, selected.Category?.Name, suggestion);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await using (var scope = Controller.Services.CreateScope())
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

        await ReloadAfterEditAsync(selected.Id);
    });

    /// <summary>İçe aktarılan sese AI etiketlerini ekler; eklenen etiket sayısını döndürür. AI hatası çağırana fırlar.</summary>
    private async Task<int> AutoTagAsync(AudioTrack track, IReadOnlyList<string> categoryNames)
    {
        var suggestion = await Controller.Services.Ai.SuggestTagsAsync(track.Title, categoryNames);
        LogAiPrompt("AI etiket önerisi istendi.", track.Title);
        if (suggestion.Tags.Count == 0) return 0;

        await using var scope = Controller.Services.CreateScope();
        await scope.Tracks.SetTagsAsync(track.Id, suggestion.Tags);
        return suggestion.Tags.Count;
    }

    private Task ToggleFavoriteAsync(int slotNumber) => RunSafeAsync(async () =>
    {
        if (_detail.Track is not { } track) return;
        if (Controller.GetFavorite(slotNumber)?.AudioTrackId == track.Id)
            await Controller.ClearFavoriteAsync(slotNumber);
        else
            await Controller.AssignFavoriteAsync(slotNumber, track.Id);
    });

    private Task DeleteSelectedAsync() => RunSafeAsync(async () =>
    {
        if (_detail.Track is not { } selected) return;
        var used = Controller.FavoritesOf(selected.Id);
        var note = used.Count > 0 ? $"Bu sesi kullanan favoriler boşaltılacak: {string.Join(", ", used)}.\n" : string.Empty;
        var answer = XtraMessageBox.Show(this,
            $"'{selected.Title}' kütüphaneden silinsin mi?\n\n{note}Dosya diskten silinmez. Bu işlem geri alınamaz.",
            "Ses Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        await Controller.DeleteTrackAsync(selected);
    });

    private Task ManageCategoriesAsync() => RunSafeAsync(async () =>
    {
        using var form = new CategoryManagementForm(Controller.Services);
        form.ShowDialog(this);
        if (form.Changed)
            await Controller.ReloadLibraryAsync();
    });

    private Task ExportAsync() => RunSafeAsync(() =>
    {
        using var dialog = new XtraSaveFileDialog
        {
            Title = "Excel'e Aktar",
            Filter = "Excel çalışma kitabı (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            FileName = "MicBridge_Kutuphane.xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return Task.CompletedTask;

        _grid.ExportToXlsx(dialog.FileName);
        ShowInfo($"Kütüphane dışa aktarıldı:\n{dialog.FileName}");
        return Task.CompletedTask;
    });

    // Favourite tiles show the title, so a renamed favourite is reloaded as well.
    private async Task ReloadAfterEditAsync(int trackId)
    {
        await Controller.ReloadLibraryAsync();
        if (Controller.FavoritesOf(trackId).Count > 0)
            await Controller.ReloadFavoritesAsync();
    }

    private void LogAiPrompt(string description, string details) =>
        Controller.Services.RunInBackground(s => s.ActivityLog.LogAsync(ActivityType.AiPrompt, description, details));

    private void ShowInfo(string message) => Host.ShowInfo(message);
    private void ShowWarning(string message) => Host.ShowWarning(message);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _playTimer.Dispose();
        base.Dispose(disposing);
    }
}
