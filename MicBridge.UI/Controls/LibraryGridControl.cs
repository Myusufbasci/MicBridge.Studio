using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Dialogs;
using MicBridge.UI.Localization;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// DevExpress GridControl-powered audio library manager with live FindPanel search,
/// category grouping, inline preview playback, right-click actions,
/// and drag-and-drop source support into Soundboard slots.
/// </summary>
public class LibraryGridControl : XtraUserControl, IStudioThemeAware, IStudioLanguageAware
{
    private readonly IAudioTrackService _trackService;
    private readonly ICategoryService _categoryService;
    private readonly IAudioEngineService _audioEngine;
    private readonly IAiAssistantService _aiService;
    private readonly INotificationService _notifications;

    private StudioPalette _palette = StudioThemeManager.CurrentPalette;
    private List<TrackRowViewModel> _rows = new();
    private int? _previewingTrackId;

    private PanelControl _toolbarPanel = null!;
    private SimpleButton _btnAdd = null!;
    private SimpleButton _btnEdit = null!;
    private SimpleButton _btnDelete = null!;
    private SimpleButton _btnCategories = null!;
    private LabelControl _hintLabel = null!;
    private RepositoryItemButtonEdit _playButtonEditor = null!;

    private GridColumn _colPlay = null!;
    private GridColumn _colTitle = null!;
    private GridColumn _colCategory = null!;
    private GridColumn _colDuration = null!;
    private GridColumn _colFormat = null!;
    private GridColumn _colTags = null!;
    private GridColumn _colPlays = null!;
    private GridColumn _colSize = null!;

    private GridHitInfo? _dragDownHitInfo;

    public GridControl TracksGridControl { get; private set; } = null!;
    public GridView TracksGridView { get; private set; } = null!;

    public event EventHandler<AudioTrack>? TrackAssignToSlotRequested;
    public event EventHandler? LibraryChanged;

    public LibraryGridControl(
        IAudioTrackService trackService,
        ICategoryService categoryService,
        IAudioEngineService audioEngine,
        IAiAssistantService aiService,
        INotificationService notifications)
    {
        _trackService = trackService ?? throw new ArgumentNullException(nameof(trackService));
        _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
        _audioEngine = audioEngine ?? throw new ArgumentNullException(nameof(audioEngine));
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));

        BuildLayout();
        ApplyLanguage();
        ApplyTheme(StudioThemeManager.CurrentPalette);
    }

    private void BuildLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(12);

        // Top toolbar card
        _toolbarPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(10, 8, 10, 8)
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _btnAdd = CreateToolbarButton("Yeni Ses Ekle", "plus", 130);
        _btnAdd.Click += async (_, _) => await ShowAddTrackDialogAsync();

        _btnEdit = CreateToolbarButton("Düzenle", "edit", 94);
        _btnEdit.Click += async (_, _) => await EditSelectedTrackAsync();

        _btnDelete = CreateToolbarButton("Sil", "delete", 74);
        _btnDelete.Click += async (_, _) => await DeleteSelectedTrackAsync();

        _btnCategories = CreateToolbarButton("Kategoriler", "settings", 112);
        _btnCategories.Click += async (_, _) => await ShowCategoryManagerAsync();

        leftFlow.Controls.AddRange(new Control[]
        {
            _btnAdd, _btnEdit, _btnDelete, _btnCategories
        });

        _hintLabel = new LabelControl
        {
            Visible = false,
            Width = 0
        };

        _toolbarPanel.Controls.Add(leftFlow);
        _toolbarPanel.SizeChanged += (_, _) => FitLibraryActions();

        // Spacer
        var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

        // DevExpress GridControl + GridView
        TracksGridControl = new GridControl { Dock = DockStyle.Fill };
        TracksGridView = new GridView(TracksGridControl);
        TracksGridControl.MainView = TracksGridView;

        _playButtonEditor = new RepositoryItemButtonEdit
        {
            TextEditStyle = TextEditStyles.HideTextEditor
        };
        _playButtonEditor.Buttons[0].Kind = ButtonPredefines.Glyph;
        _playButtonEditor.Buttons[0].ToolTip = "Ön Dinle / Durdur";
        _playButtonEditor.ButtonClick += async (_, _) => await TogglePreviewSelectedTrackAsync();
        TracksGridControl.RepositoryItems.Add(_playButtonEditor);

        ConfigureGridView();

        Controls.Add(TracksGridControl);
        Controls.Add(spacer);
        Controls.Add(_toolbarPanel);
    }

    private void ConfigureGridView()
    {
        var v = TracksGridView;
        v.OptionsBehavior.Editable = true;
        v.OptionsBehavior.ReadOnly = false;
        v.OptionsSelection.EnableAppearanceFocusedCell = false;
        v.OptionsView.ShowGroupPanel = false;
        v.OptionsView.ShowButtonMode = ShowButtonModeEnum.ShowAlways;

        // Always-visible live FindPanel
        v.OptionsFind.AlwaysVisible = true;
        v.OptionsFind.FindNullPrompt = "Ses, etiket veya kategori ara...";
        v.OptionsFind.ShowClearButton = true;
        v.OptionsFind.ShowFindButton = false;
        v.OptionsFind.HighlightFindResults = true;

        v.Columns.Clear();

        _colPlay = new GridColumn
        {
            FieldName = nameof(TrackRowViewModel.PlayAction),
            Caption = StudioLocalizationManager.T("library.col.play"),
            Visible = true,
            VisibleIndex = 0,
            Width = 66,
            MinWidth = 62,
            MaxWidth = 72,
            ColumnEdit = _playButtonEditor
        };
        _colPlay.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Center;
        _colPlay.AppearanceHeader.Options.UseTextOptions = true;
        _colPlay.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        _colPlay.AppearanceCell.Options.UseTextOptions = true;
        _playButtonEditor.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _playButtonEditor.Appearance.Options.UseTextOptions = true;
        _playButtonEditor.Buttons[0].ImageOptions.Location = ImageLocation.MiddleCenter;
        _colPlay.OptionsColumn.AllowEdit = true;
        _colPlay.OptionsColumn.AllowSort = DefaultBoolean.False;
        _colPlay.OptionsColumn.AllowGroup = DefaultBoolean.False;
        _colPlay.OptionsFilter.AllowFilter = false;

        _colTitle = CreateReadOnlyColumn(nameof(TrackRowViewModel.Title), StudioLocalizationManager.T("library.col.title"), 1, 220);
        _colCategory = CreateReadOnlyColumn(nameof(TrackRowViewModel.CategoryName), StudioLocalizationManager.T("library.col.category"), 2, 130);
        _colDuration = CreateReadOnlyColumn(nameof(TrackRowViewModel.DurationFormatted), StudioLocalizationManager.T("library.col.duration"), 3, 72);
        _colDuration.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        _colDuration.AppearanceCell.Options.UseTextOptions = true;

        _colFormat = CreateReadOnlyColumn(nameof(TrackRowViewModel.Format), StudioLocalizationManager.T("library.col.format"), 4, 68);
        _colFormat.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        _colFormat.AppearanceCell.Options.UseTextOptions = true;

        _colTags = CreateReadOnlyColumn(nameof(TrackRowViewModel.TagsFormatted), StudioLocalizationManager.T("library.col.tags"), 5, 220);

        _colPlays = CreateReadOnlyColumn(nameof(TrackRowViewModel.PlayCount), StudioLocalizationManager.T("library.col.plays"), 6, 72);
        _colPlays.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        _colPlays.AppearanceCell.Options.UseTextOptions = true;

        _colSize = CreateReadOnlyColumn(nameof(TrackRowViewModel.FileSizeKb), StudioLocalizationManager.T("library.col.size"), 7, 88);
        _colSize.DisplayFormat.FormatType = FormatType.Numeric;
        _colSize.DisplayFormat.FormatString = "N1";
        _colSize.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        _colSize.AppearanceCell.Options.UseTextOptions = true;

        v.Columns.AddRange(new[]
        {
            _colPlay, _colTitle, _colCategory, _colDuration, _colFormat, _colTags, _colPlays, _colSize
        });

        v.RowCellStyle += OnRowCellStyle;
        v.PopupMenuShowing += OnPopupMenuShowing;
        v.DoubleClick += async (_, _) => await TogglePreviewSelectedTrackAsync();
        v.MouseDown += OnGridViewMouseDown;
        v.MouseMove += OnGridViewMouseMove;
    }

    private static GridColumn CreateReadOnlyColumn(string fieldName, string caption, int visibleIndex, int width)
    {
        var col = new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Visible = true,
            VisibleIndex = visibleIndex,
            Width = width
        };
        col.OptionsColumn.AllowEdit = false;
        col.OptionsColumn.ReadOnly = true;
        return col;
    }

    private static SimpleButton CreateToolbarButton(string text, string iconKey, int width)
    {
        var btn = new SimpleButton
        {
            Text = text,
            AccessibleName = text,
            ToolTip = text,
            Width = width,
            Height = 36,
            Margin = new Padding(0, 0, 6, 0),
            Tag = iconKey
        };
        btn.ImageOptions.SvgImageSize = new Size(15, 15);
        btn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        btn.ImageOptions.ImageToTextIndent = 6;
        return btn;
    }

    public async Task RefreshDataAsync()
    {
        try
        {
            var tracks = await _trackService.GetAllAsync();
            _rows = tracks
                .OrderByDescending(t => t.PlayCount)
                .ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
                .Select(TrackRowViewModel.FromEntity)
                .ToList();

            TracksGridControl.DataSource = new BindingList<TrackRowViewModel>(_rows);
            TracksGridView.RefreshData();
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Kütüphane Yüklenemedi", ex.Message);
        }
    }

    public async Task ShowAddTrackDialogAsync()
    {
        try
        {
            var categories = await _categoryService.GetAllAsync();
            if (categories.Count == 0)
            {
                _notifications.ShowWarning("Kategori Bulunamadı", "Önce en az bir kategori oluşturun.");
                return;
            }

            using var dialog = new AudioTrackEditDialog(categories, _aiService, _notifications, _palette);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            await _trackService.CreateAsync(dialog.ResultTrack, validateFileExists: true);
            _notifications.ShowSuccess("Ses Eklendi", $"'{dialog.ResultTrack.Title}' kütüphaneye eklendi.");
            await RefreshDataAsync();
            LibraryChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (MicBridgeException ex)
        {
            _notifications.ShowWarning("Ses Eklenemedi", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Ses Ekleme Hatası", ex.Message);
        }
    }

    public async Task ShowCategoryManagerAsync()
    {
        using var dialog = new CategoryManagerDialog(_categoryService, _notifications, _palette);
        dialog.ShowDialog(FindForm());

        if (dialog.HasChanges)
        {
            await RefreshDataAsync();
            LibraryChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task EditSelectedTrackAsync()
    {
        var selected = GetFocusedTrack();
        if (selected is null)
        {
            _notifications.ShowInfo("Seçim Gerekli", "Düzenlemek için listeden bir ses seçin.");
            return;
        }

        try
        {
            var categories = await _categoryService.GetAllAsync();
            using var dialog = new AudioTrackEditDialog(categories, _aiService, _notifications, _palette, selected);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            await _trackService.UpdateAsync(dialog.ResultTrack);
            _notifications.ShowSuccess("Ses Güncellendi", $"'{dialog.ResultTrack.Title}' kaydedildi.");
            await RefreshDataAsync();
            LibraryChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (MicBridgeException ex)
        {
            _notifications.ShowWarning("Güncelleme Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Güncelleme Hatası", ex.Message);
        }
    }

    private async Task DeleteSelectedTrackAsync()
    {
        var selected = GetFocusedTrack();
        if (selected is null)
        {
            _notifications.ShowInfo("Seçim Gerekli", "Silmek için listeden bir ses seçin.");
            return;
        }

        var confirm = StudioThemeManager.ShowMessageBox(
            FindForm(),
            $"'{selected.Title}' sesini kütüphaneden silmek istediğinize emin misiniz?",
            "Sesi Sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            if (_previewingTrackId == selected.Id)
            {
                _audioEngine.StopPreview();
                _previewingTrackId = null;
            }

            await _trackService.DeleteAsync(selected.Id);
            _notifications.ShowInfo("Ses Silindi", $"'{selected.Title}' kaldırıldı.");
            await RefreshDataAsync();
            LibraryChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Silme Hatası", ex.Message);
        }
    }

    private async Task TogglePreviewSelectedTrackAsync()
    {
        var selected = GetFocusedTrack();
        if (selected is null)
        {
            return;
        }

        try
        {
            if (_previewingTrackId == selected.Id)
            {
                _audioEngine.StopPreview();
                _previewingTrackId = null;
                UpdatePlayIcon();
                return;
            }

            _previewingTrackId = selected.Id;
            UpdatePlayIcon();
            await _audioEngine.PreviewFileAsync(selected.FilePath, selected.DefaultVolume);
            await _trackService.IncrementPlayCountAsync(selected.Id);

            if (_rows.FirstOrDefault(r => r.Id == selected.Id) is { } row)
            {
                row.PlayCount++;
                TracksGridView.RefreshRow(TracksGridView.FocusedRowHandle);
            }
        }
        catch (Exception ex)
        {
            _previewingTrackId = null;
            UpdatePlayIcon();
            _notifications.ShowWarning("Ön Dinleme Başarısız", ex.Message);
        }
    }

    private AudioTrack? GetFocusedTrack()
    {
        return TracksGridView.GetFocusedRow() is TrackRowViewModel vm ? vm.Track : null;
    }

    private void OnRowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (TracksGridView.GetRow(e.RowHandle) is not TrackRowViewModel vm)
        {
            return;
        }

        if (e.Column.FieldName == nameof(TrackRowViewModel.CategoryName))
        {
            var catColor = StudioThemeManager.Hex(vm.CategoryColorHex);
            var readable = StudioPaletteTokens.EnsureReadableAccent(catColor, _palette.Surface, 4.2);
            e.Appearance.ForeColor = readable;
            e.Appearance.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
        else if (e.Column.FieldName == nameof(TrackRowViewModel.Format))
        {
            e.Appearance.ForeColor = _palette.Accent;
            e.Appearance.Font = new Font("Consolas", 8.5f, FontStyle.Bold);
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
        else if (e.Column.FieldName == nameof(TrackRowViewModel.TagsFormatted))
        {
            e.Appearance.ForeColor = _palette.Secondary;
            e.Appearance.Font = new Font("Segoe UI", 8.5f);
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
    }

    private void OnPopupMenuShowing(object sender, PopupMenuShowingEventArgs e)
    {
        if (e.MenuType != GridMenuType.Row || e.HitInfo.RowHandle < 0)
        {
            return;
        }

        TracksGridView.FocusedRowHandle = e.HitInfo.RowHandle;
        var track = GetFocusedTrack();
        if (track is null)
        {
            return;
        }

        e.Menu ??= new DevExpress.XtraGrid.Menu.GridViewMenu(TracksGridView);
        e.Menu.Items.Clear();

        var itemPreview = new DXMenuItem(StudioLocalizationManager.TM("library.menu.preview"), async (_, _) => await TogglePreviewSelectedTrackAsync());
        itemPreview.ImageOptions.SvgImage = StudioSvgIcons.Get("play", _palette.Accent);

        var itemAssign = new DXMenuItem(StudioLocalizationManager.TM("library.menu.assign"), (_, _) => TrackAssignToSlotRequested?.Invoke(this, track));
        itemAssign.ImageOptions.SvgImage = StudioSvgIcons.Get("soundboard", _palette.Accent);

        var itemEdit = new DXMenuItem(StudioLocalizationManager.TM("library.btn.edit"), async (_, _) => await EditSelectedTrackAsync());
        itemEdit.ImageOptions.SvgImage = StudioSvgIcons.Get("edit", _palette.Text);

        var itemDelete = new DXMenuItem(StudioLocalizationManager.TM("library.btn.delete"), async (_, _) => await DeleteSelectedTrackAsync())
        {
            BeginGroup = true
        };
        itemDelete.ImageOptions.SvgImage = StudioSvgIcons.Get("delete", _palette.Danger);

        e.Menu.Items.Add(itemPreview);
        e.Menu.Items.Add(itemAssign);
        e.Menu.Items.Add(itemEdit);
        e.Menu.Items.Add(itemDelete);
    }

    private void OnGridViewMouseDown(object? sender, MouseEventArgs e)
    {
        _dragDownHitInfo = null;
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var hit = TracksGridView.CalcHitInfo(e.Location);
        if (hit.InRow && hit.RowHandle >= 0 && hit.Column?.FieldName != nameof(TrackRowViewModel.PlayAction))
        {
            _dragDownHitInfo = hit;
        }
    }

    private void OnGridViewMouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _dragDownHitInfo is null)
        {
            return;
        }

        var dragSize = SystemInformation.DragSize;
        var dragRect = new Rectangle(
            _dragDownHitInfo.HitPoint.X - (dragSize.Width / 2),
            _dragDownHitInfo.HitPoint.Y - (dragSize.Height / 2),
            dragSize.Width,
            dragSize.Height);

        if (dragRect.Contains(e.Location))
        {
            return;
        }

        if (TracksGridView.GetRow(_dragDownHitInfo.RowHandle) is TrackRowViewModel vm)
        {
            _dragDownHitInfo = null;
            TracksGridControl.DoDragDrop(vm.Track, DragDropEffects.Copy);
        }
    }

    private void UpdatePlayIcon()
    {
        _playButtonEditor.Buttons[0].ImageOptions.SvgImage = StudioSvgIcons.Get("play", _palette.Accent);
        _playButtonEditor.Buttons[0].ImageOptions.SvgImageSize = new Size(14, 14);
    }

    public void ApplyLanguage()
    {
        UpdateToolbarButton(_btnAdd, StudioLocalizationManager.T("library.btn.add"), minWidth: 112);
        UpdateToolbarButton(_btnEdit, StudioLocalizationManager.T("library.btn.edit"), minWidth: 82);
        UpdateToolbarButton(_btnDelete, StudioLocalizationManager.T("library.btn.delete"), minWidth: 74);
        UpdateToolbarButton(_btnCategories, StudioLocalizationManager.T("library.btn.categories"), minWidth: 98);

        FitLibraryActions();
        _hintLabel.Text = StudioLocalizationManager.T("library.hint");

        TracksGridView.GroupPanelText = StudioLocalizationManager.T("library.group_panel");
        TracksGridView.OptionsFind.FindNullPrompt = StudioLocalizationManager.T("library.search_placeholder");

        _colPlay.Caption = StudioLocalizationManager.T("library.col.play");
        _colTitle.Caption = StudioLocalizationManager.T("library.col.title");
        _colCategory.Caption = StudioLocalizationManager.T("library.col.category");
        _colDuration.Caption = StudioLocalizationManager.T("library.col.duration");
        _colFormat.Caption = StudioLocalizationManager.T("library.col.format");
        _colTags.Caption = StudioLocalizationManager.T("library.col.tags");
        _colPlays.Caption = StudioLocalizationManager.T("library.col.plays");
        _colSize.Caption = StudioLocalizationManager.T("library.col.size");

        _playButtonEditor.Buttons[0].ToolTip = StudioLocalizationManager.T("library.preview_tooltip");
        TracksGridView.Invalidate();
    }

    private void FitLibraryActions() =>
        StudioThemeManager.FitActions(_toolbarPanel, _btnAdd, _btnEdit, _btnDelete, _btnCategories);

    private static void UpdateToolbarButton(SimpleButton button, string rawText, int minWidth)
    {
        button.ToolTip = button.AccessibleName = rawText;
        button.Text = StudioLocalizationManager.EscapeMnemonic(rawText);
        var measured = TextRenderer.MeasureText(rawText, button.Appearance.Font).Width + 44;
        button.Width = Math.Max(minWidth, Math.Min(175, measured));
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        StudioThemeManager.StylePanelCard(_toolbarPanel, _palette);
        StudioThemeManager.StyleGridView(TracksGridView, _palette);

        StudioThemeManager.StyleButton(_btnAdd, _palette, isPrimary: true);
        StudioThemeManager.StyleButton(_btnEdit, _palette);
        StudioThemeManager.StyleButton(_btnDelete, _palette, isDanger: true);
        StudioThemeManager.StyleButton(_btnCategories, _palette);

        var primaryIconColor = StudioPaletteTokens.RelativeLuminance(_palette.Accent) > 0.55
            ? Color.FromArgb(16, 16, 20)
            : Color.White;
        _btnAdd.ImageOptions.SvgImage = StudioSvgIcons.Get("plus", primaryIconColor);
        _btnEdit.ImageOptions.SvgImage = StudioSvgIcons.Get("edit", _palette.Text);
        _btnDelete.ImageOptions.SvgImage = StudioSvgIcons.Get("delete", Color.White);
        _btnCategories.ImageOptions.SvgImage = StudioSvgIcons.Get("settings", _palette.Text);

        _hintLabel.Appearance.ForeColor = _palette.Muted;
        _hintLabel.Appearance.Options.UseForeColor = true;

        UpdatePlayIcon();
        StudioThemeManager.StyleInlineButtonEdit(_playButtonEditor, _palette);
        TracksGridView.Invalidate();
    }

    private sealed class TrackRowViewModel
    {
        public AudioTrack Track { get; init; } = null!;
        public int Id { get; init; }
        public string PlayAction => string.Empty;
        public string Title { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public string CategoryColorHex { get; init; } = "#10B981";
        public string DurationFormatted { get; init; } = "00:00";
        public string Format { get; init; } = "WAV";
        public string TagsFormatted { get; init; } = string.Empty;
        public int PlayCount { get; set; }
        public double FileSizeKb { get; init; }

        public static TrackRowViewModel FromEntity(AudioTrack track)
        {
            var duration = TimeSpan.FromSeconds(Math.Max(0, track.DurationSeconds));
            var durationText = duration.TotalHours >= 1
                ? duration.ToString(@"hh\:mm\:ss")
                : duration.ToString(@"mm\:ss");

            var tags = track.GetTagList();
            var formattedTags = tags.Count > 0
                ? string.Join("  ", tags.Select(t => t.StartsWith('#') ? t : $"#{t}"))
                : "—";

            return new TrackRowViewModel
            {
                Track = track,
                Id = track.Id,
                Title = track.Title,
                CategoryName = track.Category?.Name ?? "Genel",
                CategoryColorHex = track.Category?.ColorHex ?? "#10B981",
                DurationFormatted = durationText,
                Format = track.Format,
                TagsFormatted = formattedTags,
                PlayCount = track.PlayCount,
                FileSizeKb = track.FileSizeKb
            };
        }
    }
}
