using DevExpress.XtraEditors;
using MicBridge.Core.Entities;

namespace MicBridge.UI.Controls;

/// <summary>
/// 8 sütun x 4 satır = 32 slotluk soundboard matrisi (DevExpress TileControl).
/// Yalnızca görünümden sorumludur; tıklama ve menü istekleri olay olarak forma iletilir.
/// </summary>
public class SoundboardPanelControl : XtraUserControl
{
    public const int Columns = 8;
    public const int Rows = 4;
    public const int SlotCount = Columns * Rows;

    private static readonly Color EmptyColor = Color.FromArgb(44, 46, 52);
    private static readonly Color AssignedColor = Color.FromArgb(38, 64, 96);
    private static readonly Color PlayingColor = Color.FromArgb(230, 126, 34);
    private static readonly Color MissingColor = Color.FromArgb(150, 48, 40);

    private readonly TileControl _tiles = new();
    private readonly Dictionary<int, SlotView> _views = new();

    private sealed class SlotView
    {
        public required TileItem Item { get; init; }
        public required TileItemElement Title { get; init; }
        public required TileItemElement Hotkey { get; init; }
        public required TileItemElement State { get; init; }
        public SoundboardSlot? Slot { get; set; }
        public bool FileMissing { get; set; }
        public bool Playing { get; set; }
    }

    /// <summary>Sol tıklanan slot numarası.</summary>
    public event EventHandler<int>? SlotClicked;

    /// <summary>Sağ tıklanan slot numarası ve menünün açılacağı ekran noktası.</summary>
    public event EventHandler<(int SlotNumber, Point ScreenPoint)>? SlotMenuRequested;

    /// <summary>En son tıklanan (seçili) slot; seçim yoksa null.</summary>
    public int? SelectedSlot { get; private set; }

    public SoundboardPanelControl()
    {
        _tiles.Dock = DockStyle.Fill;
        _tiles.Orientation = Orientation.Vertical;
        _tiles.ColumnCount = Columns;
        _tiles.ScrollMode = TileControlScrollMode.None;
        _tiles.AllowDrag = false;
        _tiles.AllowSelectedItem = true;
        _tiles.ShowGroupText = false;
        _tiles.IndentBetweenItems = 8;
        _tiles.Padding = new Padding(12);
        _tiles.ItemClick += (_, e) => OnTileClicked(e.Item, false);
        _tiles.RightItemClick += (_, e) => OnTileClicked(e.Item, true);

        var group = new TileGroup();
        for (int n = 1; n <= SlotCount; n++)
            group.Items.Add(CreateTile(n));
        _tiles.Groups.Add(group);

        Controls.Add(_tiles);
        Resize += (_, _) => FitTiles();
    }

    /// <summary>Slotun içeriğini gösterir; dosyası bulunamayan slot uyarı rengiyle işaretlenir.</summary>
    public void SetSlot(SoundboardSlot slot, bool fileMissing)
    {
        var view = _views[slot.SlotNumber];
        view.Slot = slot;
        view.FileMissing = fileMissing;
        view.Title.Text = slot.IsAssigned ? slot.AudioTrack?.Title ?? $"Ses #{slot.AudioTrackId}" : "Boş";
        view.Hotkey.Text = slot.HotkeyChord ?? string.Empty;
        ApplyStyle(view);
    }

    public SoundboardSlot? GetSlot(int slotNumber) => _views.TryGetValue(slotNumber, out var v) ? v.Slot : null;

    public bool IsFileMissing(int slotNumber) => _views.TryGetValue(slotNumber, out var v) && v.FileMissing;

    public IEnumerable<SoundboardSlot> Slots => _views.Values.Where(v => v.Slot != null).Select(v => v.Slot!);

    /// <summary>Oynatılıyor durumunu yeniler; yalnızca değişen kutular yeniden boyanır.</summary>
    public void RefreshPlaying(Func<int, bool> isPlaying)
    {
        foreach (var (number, view) in _views)
        {
            bool playing = isPlaying(number);
            if (playing == view.Playing) continue;
            view.Playing = playing;
            ApplyStyle(view);
        }
    }

    private TileItem CreateTile(int number)
    {
        var item = new TileItem { ItemSize = TileItemSize.Medium, Tag = number, AllowAnimation = false };
        var numberElement = new TileItemElement { Text = number.ToString(), TextAlignment = TileItemContentAlignment.TopLeft };
        numberElement.Appearance.Normal.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        var title = new TileItemElement { Text = "Boş", TextAlignment = TileItemContentAlignment.MiddleCenter };
        title.Appearance.Normal.Font = new Font("Segoe UI Semibold", 10f);
        title.Appearance.Normal.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        var hotkey = new TileItemElement { TextAlignment = TileItemContentAlignment.BottomLeft };
        var state = new TileItemElement { TextAlignment = TileItemContentAlignment.BottomRight };
        state.Appearance.Normal.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        foreach (var element in new[] { numberElement, title, hotkey, state }) item.Elements.Add(element);

        var view = new SlotView { Item = item, Title = title, Hotkey = hotkey, State = state };
        _views[number] = view;
        ApplyStyle(view);
        return item;
    }

    private static void ApplyStyle(SlotView view)
    {
        bool assigned = view.Slot?.IsAssigned == true;
        var color = view.Playing ? PlayingColor
            : view.FileMissing ? MissingColor
            : assigned ? AssignedColor
            : EmptyColor;

        var normal = view.Item.AppearanceItem.Normal;
        normal.BackColor = color;
        normal.BorderColor = view.Playing ? Color.White : ControlPaint.Light(color, 0.3f);
        normal.ForeColor = assigned || view.Playing ? Color.White : Color.FromArgb(140, 140, 150);
        view.Item.AppearanceItem.Hovered.BackColor = ControlPaint.Light(color, 0.25f);
        view.State.Text = view.Playing ? "▶ ÇALIYOR" : view.FileMissing ? "⚠ DOSYA YOK" : string.Empty;
    }

    private void OnTileClicked(TileItem item, bool right)
    {
        int number = (int)item.Tag;
        SelectedSlot = number;
        _tiles.SelectedItem = item;
        if (right)
            SlotMenuRequested?.Invoke(this, (number, MousePosition));
        else
            SlotClicked?.Invoke(this, number);
    }

    // Square tiles sized so all 8 x 4 always fit the visible area without scrolling.
    private void FitTiles()
    {
        int indent = _tiles.IndentBetweenItems;
        int width = ClientSize.Width - _tiles.Padding.Horizontal - indent * (Columns - 1) - 4;
        int height = ClientSize.Height - _tiles.Padding.Vertical - indent * (Rows - 1) - 4;
        int size = Math.Min(width / Columns, height / Rows);
        if (size >= 40)
            _tiles.ItemSize = size;
    }
}
