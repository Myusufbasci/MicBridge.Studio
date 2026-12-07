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
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// DevExpress GridControl-powered audio library manager with live FindPanel search,
/// category grouping, inline preview playback, Excel/PDF export, right-click actions,
/// and drag-and-drop source support into Soundboard slots.
/// </summary>
public class LibraryGridControl : XtraUserControl, IStudioThemeAware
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
    private SimpleButton _btnExcel = null!;
    private SimpleButton _btnPdf = null!;
    private LabelControl _hintLabel = null!;
    private RepositoryItemButtonEdit _playButtonEditor = null!;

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

        _btnExcel = CreateToolbarButton("Excel", "export", 82);
        _btnExcel.Click += (_, _) => ExportToExcel();

        _btnPdf = CreateToolbarButton("PDF", "report", 76);
        _btnPdf.Click += (_, _) => ExportToPdf();

        leftFlow.Controls.AddRange(new Control[]
        {
            _btnAdd, _btnEdit, _btnDelete, _btnCategories, _btnExcel, _btnPdf
        });

        _hintLabel = new LabelControl
        {
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 260,
            Text = "İpucu: Sesi Soundboard slotuna sürükleyip bırakabilirsiniz",
            Appearance =
            {
                Font = new Font("Segoe UI", 8.25f, FontStyle.Italic),
                TextOptions =
                {
                    HAlignment = HorzAlignment.Far,
                    VAlignment = VertAlignment.Center,
                    WordWrap = WordWrap.Wrap
                }
            }
        };

        _toolbarPanel.Controls.Add(_hintLabel);
        _toolbarPanel.Controls.Add(leftFlow);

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
        v.OptionsView.ShowGroupPanel = true;
        v.GroupPanelText = "Kategoriye göre gruplamak için sütun başlığını buraya sürükleyin";
        v.OptionsView.ShowButtonMode = ShowButtonModeEnum.ShowAlways;

        // Always-visible live FindPanel
        v.OptionsFind.AlwaysVisible = true;
        v.OptionsFind.FindNullPrompt = "Ses, etiket veya kategori ara...";
        v.OptionsFind.ShowClearButton = true;
        v.OptionsFind.ShowFindButton = false;
        v.OptionsFind.HighlightFindResults = true;

        v.Columns.Clear();

        var colPlay = new GridColumn
        {
            FieldName = nameof(TrackRowViewModel.PlayAction),
            Caption = "Dinle",
            Visible = true,
            VisibleIndex = 0,
            Width = 54,
            MaxWidth = 60,
            ColumnEdit = _playButtonEditor
        };
        colPlay.OptionsColumn.AllowEdit = true;
        colPlay.OptionsColumn.AllowSort = DefaultBoolean.False;
        colPlay.OptionsColumn.AllowGroup = DefaultBoolean.False;
        colPlay.OptionsFilter.AllowFilter = false;

        var colTitle = CreateReadOnlyColumn(nameof(TrackRowViewModel.Title), "Başlık", 1, 220);
        var colCategory = CreateReadOnlyColumn(nameof(TrackRowViewModel.CategoryName), "Kategori", 2, 130);
        var colDuration = CreateReadOnlyColumn(nameof(TrackRowViewModel.DurationFormatted), "Süre", 3, 72);
        colDuration.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        colDuration.AppearanceCell.Options.UseTextOptions = true;

        var colFormat = CreateReadOnlyColumn(nameof(TrackRowViewModel.Format), "Format", 4, 68);
        colFormat.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        colFormat.AppearanceCell.Options.UseTextOptions = true;

        var colTags = CreateReadOnlyColumn(nameof(TrackRowViewModel.TagsFormatted), "Etiketler", 5, 220);

        var colPlays = CreateReadOnlyColumn(nameof(TrackRowViewModel.PlayCount), "Çalma", 6, 72);
        colPlays.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        colPlays.AppearanceCell.Options.UseTextOptions = true;

        var colSize = CreateReadOnlyColumn(nameof(TrackRowViewModel.FileSizeKb), "Boyut (KB)", 7, 88);
        colSize.DisplayFormat.FormatType = FormatType.Numeric;
        colSize.DisplayFormat.FormatString = "N1";
        colSize.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        colSize.AppearanceCell.Options.UseTextOptions = true;

        v.Columns.AddRange(new[]
        {
            colPlay, colTitle, colCategory, colDuration, colFormat, colTags, colPlays, colSize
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

    public void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Ses Kütüphanesini Excel Olarak Dışa Aktar",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"MicBridge_Kutuphane_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            TracksGridView.ExportToXlsx(dialog.FileName);
            _notifications.ShowSuccess("Excel Dışa Aktarıldı", $"Kütüphane kaydedildi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Excel Dışa Aktarma Hatası", ex.Message);
        }
    }

    public void ExportToPdf()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Ses Kütüphanesini PDF Olarak Dışa Aktar",
            Filter = "PDF Dosyası (*.pdf)|*.pdf",
            FileName = $"MicBridge_Kutuphane_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            TracksGridView.ExportToPdf(dialog.FileName);
            _notifications.ShowSuccess("PDF Dışa Aktarıldı", $"Kütüphane kaydedildi: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("PDF Dışa Aktarma Hatası", ex.Message);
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

        var itemPreview = new DXMenuItem("Ön Dinle", async (_, _) => await TogglePreviewSelectedTrackAsync());
        itemPreview.ImageOptions.SvgImage = StudioSvgIcons.Get("play", _palette.Accent);

        var itemAssign = new DXMenuItem("Slota Ata...", (_, _) => TrackAssignToSlotRequested?.Invoke(this, track));
        itemAssign.ImageOptions.SvgImage = StudioSvgIcons.Get("soundboard", _palette.Accent);

        var itemEdit = new DXMenuItem("Düzenle", async (_, _) => await EditSelectedTrackAsync());
        itemEdit.ImageOptions.SvgImage = StudioSvgIcons.Get("edit", _palette.Text);

        var itemDelete = new DXMenuItem("Sil", async (_, _) => await DeleteSelectedTrackAsync())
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
        StudioThemeManager.StyleButton(_btnExcel, _palette);
        StudioThemeManager.StyleButton(_btnPdf, _palette);

        var primaryIconColor = StudioPaletteTokens.RelativeLuminance(_palette.Accent) > 0.55
            ? Color.FromArgb(16, 16, 20)
            : Color.White;
        _btnAdd.ImageOptions.SvgImage = StudioSvgIcons.Get("plus", primaryIconColor);
        _btnEdit.ImageOptions.SvgImage = StudioSvgIcons.Get("edit", _palette.Text);
        _btnDelete.ImageOptions.SvgImage = StudioSvgIcons.Get("delete", Color.White);
        _btnCategories.ImageOptions.SvgImage = StudioSvgIcons.Get("settings", _palette.Text);
        _btnExcel.ImageOptions.SvgImage = StudioSvgIcons.Get("export", _palette.Accent);
        _btnPdf.ImageOptions.SvgImage = StudioSvgIcons.Get("report", _palette.Amber);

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
