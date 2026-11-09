using DevExpress.Data.Filtering;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Ses kütüphanesi tablosu (DevExpress GridControl): dış arama kutusuyla canlı arama, kategori süzgeci,
/// her sütunda sıralama (varsayılan: çalma sayısı), sütun menüsünden gruplama ve Excel'e aktarma.
/// Hücreler salt okunurdur; düzenleme yan paneldeki alanlarla ve çift tıklamayla açılan pencerede yapılır.
/// </summary>
public class LibraryGridControl : XtraUserControl
{
    /// <summary>Tabloda tek satır; sıralama doğru çalışsın diye süre ve boyut gerçek türleriyle tutulur.</summary>
    private sealed class LibraryRow
    {
        public required AudioTrack Track { get; init; }
        public string Title => Track.Title;
        public string Category => Track.Category?.Name ?? "-";
        public string Tags => string.Join(" ", Track.Tags.Select(t => "#" + t.Name).OrderBy(n => n));
        public TimeSpan Duration => TimeSpan.FromSeconds(Track.DurationSeconds);
        public long SizeKb => Track.FileSizeKb;
        public int PlayCount => Track.PlayCount;
    }

    private const int FooterHeight = 32;
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private int _total;

    /// <summary>Bir satıra çift tıklandığında tetiklenir (düzenleme isteği).</summary>
    public event EventHandler? EditRequested;

    /// <summary>Seçili (odaklanan) satır değişti.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Satırda gösterilecek favori numaraları (başlığın yanındaki küçük rozetler).</summary>
    public Func<int, IReadOnlyList<int>> FavoritesOf { get; set; } = _ => Array.Empty<int>();

    public AudioTrack? SelectedTrack => (_view.GetFocusedRow() as LibraryRow)?.Track;

    /// <summary>Tabloda yüklü parçalarda kullanılan tüm etiket adları (etiket kutusu önerileri için).</summary>
    public IReadOnlyList<string> KnownTags { get; private set; } = Array.Empty<string>();

    public LibraryGridControl()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = StudioTheme.Surface;
        _grid.ViewCollection.Add(_view);
        GridStyle.Apply(_grid, _view, DrawContent);

        GridStyle.AddColumn(_view, nameof(LibraryRow.Title), "Başlık", 176);
        GridStyle.AddColumn(_view, nameof(LibraryRow.Category), "Kategori", 112, "secondary");
        GridStyle.AddColumn(_view, nameof(LibraryRow.Tags), "Etiketler", 150);
        var duration = GridStyle.AddColumn(_view, nameof(LibraryRow.Duration), "Süre", 52, GridStyle.NumericTag);
        duration.DisplayFormat.FormatType = FormatType.Custom;
        duration.DisplayFormat.FormatString = @"m\:ss";
        var size = GridStyle.AddColumn(_view, nameof(LibraryRow.SizeKb), "Boyut", 64, GridStyle.NumericTag);
        size.DisplayFormat.FormatType = FormatType.Custom;
        size.DisplayFormat.Format = new SizeFormatter();
        size.DisplayFormat.FormatString = "size";
        var plays = GridStyle.AddColumn(_view, nameof(LibraryRow.PlayCount), "Çalma", 72, GridStyle.NumericTag);
        plays.SortOrder = DevExpress.Data.ColumnSortOrder.Descending;

        _view.OptionsCustomization.AllowGroup = true;
        _view.OptionsMenu.EnableColumnMenu = true;
        _view.OptionsFind.FindDelay = 150;
        _view.DoubleClick += OnViewDoubleClick;
        _view.FocusedRowChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);
        _view.ColumnFilterChanged += (_, _) => Invalidate(FooterBounds);
        _view.CustomDrawEmptyForeground += (_, e) =>
        {
            StudioTheme.DrawText(e.Cache.Graphics, _total == 0 ? "Kütüphanede henüz ses yok" : "Eşleşen ses yok",
                StudioTheme.Sans(13), StudioTheme.TextMuted, e.Bounds, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.Handled = true;
        };

        Controls.Add(_grid);
    }

    /// <summary>Tabloyu verilen parçalarla doldurur; önceki seçili parça varsa yeniden seçilir.</summary>
    public void SetTracks(IReadOnlyList<AudioTrack> tracks)
    {
        int? selectedId = SelectedTrack?.Id;
        var rows = tracks.Select(t => new LibraryRow { Track = t }).ToList();
        _total = rows.Count;
        KnownTags = rows.SelectMany(r => r.Track.Tags).Select(t => t.Name).Distinct().OrderBy(n => n).ToList();

        _view.BeginUpdate();
        try
        {
            _grid.DataSource = rows;
            var match = rows.FirstOrDefault(r => r.Track.Id == selectedId);
            _view.FocusedRowHandle = match != null ? _view.FindRow(match) : 0;
        }
        finally
        {
            _view.EndUpdate();
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate(FooterBounds);
    }

    /// <summary>Başlık, kategori ve etiketlerde canlı arama.</summary>
    public void Search(string text) => _view.ApplyFindFilter(text);

    /// <summary>Yalnızca verilen kategorinin seslerini gösterir; null tümünü gösterir.</summary>
    public void FilterCategory(string? categoryName) =>
        _view.ActiveFilterCriteria = categoryName == null ? null : new BinaryOperator(nameof(LibraryRow.Category), categoryName);

    /// <summary>Rozetleri (favoriler) yeniden çizer.</summary>
    public void RefreshBadges() => _grid.Invalidate();

    /// <summary>Görünümü (arama, süzgeç, gruplama ve sıralama dahil) Excel dosyası olarak kaydeder.</summary>
    public void ExportToXlsx(string path) => _view.ExportToXlsx(path);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        _grid.SetBounds(1, 1, Width - 2, Height - FooterHeight - 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? StudioTheme.Background);
        StudioTheme.FillBox(g, ClientRectangle, StudioTheme.Surface, StudioTheme.Border, StudioTheme.Radius);
        using (var line = new Pen(StudioTheme.Border))
            g.DrawLine(line, 1, Height - FooterHeight - 1, Width - 2, Height - FooterHeight - 1);
        StudioTheme.DrawText(g, $"{_view.DataRowCount} / {_total} kayıt gösteriliyor", StudioTheme.Sans(11), StudioTheme.TextMuted,
            new Rectangle(12, Height - FooterHeight, Width - 24, FooterHeight));
    }

    private Rectangle FooterBounds => new(0, Height - FooterHeight, Width, FooterHeight);

    private bool DrawContent(DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e, Rectangle content)
    {
        if (_view.GetRow(e.RowHandle) is not LibraryRow row) return false;
        var g = e.Cache.Graphics;

        if (e.Column.FieldName == nameof(LibraryRow.Title))
        {
            var font = StudioTheme.Sans(13);
            var favorites = FavoritesOf(row.Track.Id);
            int badges = favorites.Count * 22;
            int textWidth = Math.Min(StudioTheme.MeasureText(row.Title, font) + 1, content.Width - badges);
            StudioTheme.DrawText(g, row.Title, font, StudioTheme.Text, new Rectangle(content.X, content.Y, textWidth, content.Height));
            int x = content.X + textWidth + 8;
            foreach (var number in favorites)
            {
                var badge = new Rectangle(x, content.Y + (content.Height - 16) / 2, 14, 16);
                StudioTheme.FillBox(g, badge, Color.Empty, StudioTheme.AccentLine, StudioTheme.RadiusXs);
                StudioTheme.DrawText(g, number.ToString(), StudioTheme.Mono(10), StudioTheme.AccentText, badge, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += 22;
            }

            return true;
        }

        if (e.Column.FieldName == nameof(LibraryRow.Tags))
        {
            int x = content.X;
            foreach (var tag in row.Track.Tags.Select(t => "#" + t.Name).OrderBy(n => n))
            {
                var font = StudioTheme.Sans(11);
                int width = StudioTheme.MeasureText(tag, font) + 16;
                if (x + width > content.Right) break;
                var pill = new Rectangle(x, content.Y + (content.Height - 20) / 2, width, 20);
                StudioTheme.FillBox(g, pill, StudioTheme.Surface3, StudioTheme.Border, StudioTheme.RadiusXs);
                StudioTheme.DrawText(g, tag, font, StudioTheme.TextSecondary, pill, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += width + 4;
            }

            return true;
        }

        return false;
    }

    private void OnViewDoubleClick(object? sender, EventArgs e)
    {
        var hit = _view.CalcHitInfo(_grid.PointToClient(MousePosition));
        if (hit.InRow && _view.IsDataRow(hit.RowHandle))
            EditRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Kilobayt değerini "412 KB" / "3.9 MB" olarak biçimlendirir (Excel dışa aktarımında da kullanılır).</summary>
    private sealed class SizeFormatter : IFormatProvider, ICustomFormatter
    {
        public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

        public string Format(string? format, object? arg, IFormatProvider? formatProvider) =>
            arg is long kb ? StudioTheme.FormatSize(kb) : arg?.ToString() ?? string.Empty;
    }
}
