using DevExpress.XtraEditors;
using MicBridge.Core.Entities;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Deck'teki kompakt kütüphane listesi: satıra tek tıklama sesi çalar veya durdurur. Satırlar elle çizilir,
/// kaydırma DevExpress <see cref="VScrollBar"/> ile yapılır.
/// </summary>
public class TrackListControl : XtraUserControl
{
    private const int RowHeight = 32;
    private readonly DevExpress.XtraEditors.VScrollBar _scroll = new() { Dock = DockStyle.Right, Width = 8, Visible = false };
    private IReadOnlyList<AudioTrack> _items = Array.Empty<AudioTrack>();
    private HashSet<int> _playing = new();
    private int _hoverIndex = -1;

    public TrackListControl()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = StudioTheme.Surface;
        _scroll.Scroll += (_, _) => Invalidate();
        Controls.Add(_scroll);
    }

    /// <summary>Bir satıra tıklandı (çal/durdur isteği).</summary>
    public event EventHandler<AudioTrack>? TrackClicked;

    /// <summary>Satırın çalıp çalmadığını bildiren işlev (motor sorgusu).</summary>
    public Func<int, bool> IsPlaying { get; set; } = _ => false;

    public string EmptyText { get; set; } = "Ses bulunamadı";

    public void SetItems(IReadOnlyList<AudioTrack> items)
    {
        _items = items;
        _hoverIndex = -1;
        UpdateScroll();
        RefreshPlaying(force: true);
    }

    /// <summary>Çalma durumlarını sorgular; yalnızca değişiklik varsa yeniden çizer.</summary>
    public void RefreshPlaying(bool force = false)
    {
        var now = _items.Where(t => IsPlaying(t.Id)).Select(t => t.Id).ToHashSet();
        if (!force && now.SetEquals(_playing)) return;
        _playing = now;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScroll();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_scroll.Visible) return;
        _scroll.Value = Math.Clamp(_scroll.Value - Math.Sign(e.Delta) * RowHeight * 2, 0, Math.Max(0, _scroll.Maximum - _scroll.LargeChange + 1));
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexAt(e.Y);
        if (index == _hoverIndex) return;
        _hoverIndex = index;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int index = IndexAt(e.Y);
        if (e.Button == MouseButtons.Left && index >= 0)
            TrackClicked?.Invoke(this, _items[index]);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        if (_items.Count == 0)
        {
            StudioTheme.DrawText(g, EmptyText, StudioTheme.Sans(12), StudioTheme.TextMuted, new Rectangle(0, 8, ContentWidth, 24), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int offset = _scroll.Visible ? _scroll.Value : 0;
        int first = offset / RowHeight;
        for (int i = first; i < _items.Count; i++)
        {
            int y = i * RowHeight - offset;
            if (y > Height) break;
            PaintRow(g, _items[i], new Rectangle(0, y, ContentWidth, RowHeight), i == _hoverIndex);
        }
    }

    private void PaintRow(Graphics g, AudioTrack track, Rectangle row, bool hover)
    {
        bool playing = _playing.Contains(track.Id);
        if (playing || hover)
            StudioTheme.FillBox(g, row, playing ? StudioTheme.AccentSoft : StudioTheme.Surface2, Color.Empty, StudioTheme.RadiusXs);

        // Right to left: action button, duration, first tag, then the title takes the rest.
        var action = new Rectangle(row.Right - 8 - 24, row.Y + 4, 24, 24);
        if (hover && !playing)
            StudioTheme.FillBox(g, action, StudioTheme.Surface3, Color.Empty, StudioTheme.RadiusXs);
        if (playing)
            StudioIcons.Draw(g, "stop", action, 14, StudioTheme.Accent);
        else if (hover)
            StudioIcons.Draw(g, "play", action, 14, StudioTheme.Text);

        var duration = new Rectangle(action.X - 8 - 36, row.Y, 36, row.Height);
        StudioTheme.DrawText(g, StudioTheme.FormatDuration(track.DurationSeconds), StudioTheme.Mono(12),
            playing ? StudioTheme.AccentText : StudioTheme.TextMuted, duration, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        int right = duration.X - 8;
        var tag = track.Tags.Select(t => t.Name).OrderBy(n => n).FirstOrDefault();
        if (tag != null)
            right = DrawPill(g, tag, right, row) - 8;

        StudioTheme.DrawText(g, track.Title, StudioTheme.Sans(13), playing ? StudioTheme.AccentText : StudioTheme.Text,
            Rectangle.FromLTRB(row.X + 8, row.Y, right, row.Bottom));
    }

    /// <summary>Sağ kenarı verilen yerde biten etiket kutusu çizer; sol kenarını döndürür.</summary>
    public static int DrawPill(Graphics g, string text, int right, Rectangle row)
    {
        var font = StudioTheme.Sans(11);
        int width = StudioTheme.MeasureText(text, font) + 16;
        var pill = new Rectangle(right - width, row.Y + (row.Height - 20) / 2, width, 20);
        StudioTheme.FillBox(g, pill, StudioTheme.Surface3, StudioTheme.Border, StudioTheme.RadiusXs);
        StudioTheme.DrawText(g, text, font, StudioTheme.TextSecondary, pill, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        return pill.X;
    }

    private int ContentWidth => Width - (_scroll.Visible ? _scroll.Width + 4 : 0);

    private int IndexAt(int y)
    {
        int offset = _scroll.Visible ? _scroll.Value : 0;
        int index = (y + offset) / RowHeight;
        return y >= 0 && index >= 0 && index < _items.Count ? index : -1;
    }

    private void UpdateScroll()
    {
        int total = _items.Count * RowHeight;
        bool needed = total > Height && Height > 0;
        _scroll.Visible = needed;
        if (!needed) return;
        _scroll.Minimum = 0;
        _scroll.LargeChange = Math.Max(1, Height);
        _scroll.SmallChange = RowHeight;
        _scroll.Maximum = total - 1;
        _scroll.Value = Math.Min(_scroll.Value, Math.Max(0, total - Height));
    }
}
