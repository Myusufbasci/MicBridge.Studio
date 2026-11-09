using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;

namespace MicBridge.UI.Controls;

/// <summary>
/// Ses kütüphanesini gösteren tablo: canlı arama (FindPanel), kategoriye göre gruplama ve her sütunda sıralama.
/// Hücreler salt okunurdur; düzenleme çift tıklamayla açılan pencerede yapılır.
/// </summary>
public class LibraryGridControl : XtraUserControl
{
    /// <summary>Tabloda tek satır; sıralamanın doğru çalışması için süre ve tarih gerçek türleriyle tutulur.</summary>
    private sealed class LibraryRow
    {
        public required AudioTrack Track { get; init; }
        public string Title => Track.Title;
        public string Category => Track.Category?.Name ?? "-";
        public string Tags => string.Join(", ", Track.Tags.Select(t => t.Name).OrderBy(n => n));
        public TimeSpan Duration => TimeSpan.FromSeconds(Track.DurationSeconds);
        public long SizeKb => Track.FileSizeKb;
        public string Format => Track.Format.ToString().ToUpperInvariant();
        public int PlayCount => Track.PlayCount;
        // Stored as UTC; shown in the user's local time.
        public DateTime AddedAt => Track.CreatedAt.ToLocalTime();
    }

    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();

    /// <summary>Bir satıra çift tıklandığında tetiklenir (düzenleme isteği).</summary>
    public event EventHandler? EditRequested;

    /// <summary>Odaklanan satırın ses parçası; satır yoksa null.</summary>
    public AudioTrack? SelectedTrack => (_view.GetFocusedRow() as LibraryRow)?.Track;

    /// <summary>Tabloda yüklü parçalarda kullanılan tüm etiket adları (etiket önerisi için).</summary>
    public IReadOnlyList<string> KnownTags { get; private set; } = Array.Empty<string>();

    public LibraryGridControl()
    {
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);

        var category = AddColumn(nameof(LibraryRow.Category), "Kategori");
        AddColumn(nameof(LibraryRow.Title), "Başlık");
        AddColumn(nameof(LibraryRow.Tags), "Etiketler");
        var duration = AddColumn(nameof(LibraryRow.Duration), "Süre");
        duration.DisplayFormat.FormatType = FormatType.Custom;
        duration.DisplayFormat.FormatString = @"mm\:ss";
        var size = AddColumn(nameof(LibraryRow.SizeKb), "Boyut (KB)");
        size.DisplayFormat.FormatType = FormatType.Numeric;
        size.DisplayFormat.FormatString = "N0";
        AddColumn(nameof(LibraryRow.Format), "Format");
        AddColumn(nameof(LibraryRow.PlayCount), "Çalma Sayısı");
        var added = AddColumn(nameof(LibraryRow.AddedAt), "Eklenme Tarihi");
        added.DisplayFormat.FormatType = FormatType.DateTime;
        added.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";

        // Grouped by category by default; the group panel lets the user regroup by dragging any column header.
        category.GroupIndex = 0;
        _view.OptionsView.ShowGroupPanel = true;
        _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        _view.OptionsBehavior.AutoExpandAllGroups = true;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ColumnAutoWidth = true;
        _view.OptionsFind.AlwaysVisible = true;
        _view.OptionsFind.FindNullPrompt = "Başlık, kategori veya etiket ara...";
        _view.OptionsFind.FindDelay = 200;
        _view.OptionsSelection.EnableAppearanceFocusedCell = false;
        _view.DoubleClick += OnViewDoubleClick;

        Controls.Add(_grid);
    }

    /// <summary>Tabloyu verilen parçalarla doldurur; önceki seçili parça varsa yeniden odaklanır.</summary>
    public void SetTracks(IEnumerable<AudioTrack> tracks)
    {
        int? selectedId = SelectedTrack?.Id;
        var rows = tracks.Select(t => new LibraryRow { Track = t }).ToList();
        KnownTags = rows.SelectMany(r => r.Track.Tags).Select(t => t.Name).Distinct().OrderBy(n => n).ToList();

        _view.BeginUpdate();
        try
        {
            _grid.DataSource = rows;
            _view.ExpandAllGroups();
            var match = rows.FirstOrDefault(r => r.Track.Id == selectedId);
            if (match != null)
                _view.FocusedRowHandle = _view.FindRow(match);
        }
        finally
        {
            _view.EndUpdate();
        }
    }

    /// <summary>Görünümü (arama, gruplama ve sıralama dahil) Excel dosyası olarak kaydeder.</summary>
    public void ExportToXlsx(string path) => _view.ExportToXlsx(path);

    private GridColumn AddColumn(string fieldName, string caption)
    {
        var column = _view.Columns.AddVisible(fieldName, caption);
        column.OptionsColumn.AllowEdit = false;
        column.OptionsColumn.AllowSort = DefaultBoolean.True;
        return column;
    }

    private void OnViewDoubleClick(object? sender, EventArgs e)
    {
        var hit = _view.CalcHitInfo(_grid.PointToClient(MousePosition));
        if (hit.InRow && _view.IsDataRow(hit.RowHandle))
            EditRequested?.Invoke(this, EventArgs.Empty);
    }
}
