using DevExpress.XtraEditors;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>Favori tuşunun durumu.</summary>
public enum FavoritePadState
{
    Empty,
    Ready,
    Playing,
    Missing
}

/// <summary>
/// Deck'teki üç favori tuşundan biri: kısayol, ses başlığı, süre; çalarken yeşil çerçeve ve ilerleme çizgisi.
/// </summary>
public class FavoritePad : XtraUserControl
{
    private bool _hover;
    private FavoritePadState _state;
    private string _title = string.Empty;
    private string _duration = string.Empty;
    private double _progress;

    public FavoritePad(int slotNumber, string hotkey)
    {
        SlotNumber = slotNumber;
        Hotkey = hotkey;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Size = new Size(112, 96);
    }

    public int SlotNumber { get; }
    public string Hotkey { get; }
    public FavoritePadState State => _state;

    /// <summary>Tuşun gösterdiği her şeyi tek seferde günceller; değişiklik yoksa yeniden çizmez.</summary>
    public void Show(FavoritePadState state, string title, string duration, double progress)
    {
        if (state == _state && title == _title && duration == _duration && Math.Abs(progress - _progress) < 0.002) return;
        _state = state;
        _title = title;
        _duration = duration;
        _progress = progress;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var b = ClientRectangle;
        g.Clear(Parent?.BackColor ?? StudioTheme.Surface);

        switch (_state)
        {
            case FavoritePadState.Empty:
                StudioTheme.FillBox(g, b, _hover ? StudioTheme.Surface2 : Color.Empty, _hover ? StudioTheme.BorderStrong : StudioTheme.Border, StudioTheme.Radius, dashed: true);
                StudioTheme.DrawText(g, Hotkey, StudioTheme.Mono(11), StudioTheme.TextMuted, new Rectangle(8, 8, b.Width - 16, 16));
                StudioIcons.Draw(g, "plus", new Rectangle(0, 30, b.Width, 18), 14, StudioTheme.TextMuted, 1.2f);
                StudioTheme.DrawText(g, "Boş", StudioTheme.Sans(13), StudioTheme.TextSecondary, new Rectangle(0, 50, b.Width, 20), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;

            case FavoritePadState.Playing:
                StudioTheme.FillBox(g, b, StudioTheme.AccentSoft, StudioTheme.Accent, StudioTheme.Radius);
                break;

            case FavoritePadState.Missing:
                StudioTheme.FillBox(g, b, StudioTheme.Surface2, StudioTheme.Blend(StudioTheme.Amber, StudioTheme.Surface, 0.45f), StudioTheme.Radius);
                break;

            default:
                StudioTheme.FillBox(g, b, _hover ? StudioTheme.Surface3 : StudioTheme.Surface2, StudioTheme.Border, StudioTheme.Radius);
                break;
        }

        bool playing = _state == FavoritePadState.Playing;
        StudioTheme.DrawText(g, Hotkey, StudioTheme.Mono(11), playing ? StudioTheme.AccentText : StudioTheme.TextMuted, new Rectangle(8, 8, b.Width - 30, 16));
        if (playing)
            StudioIcons.Draw(g, "speaker", new Rectangle(b.Width - 8 - 14, 9, 14, 14), 14, StudioTheme.Accent);

        // Title: up to two lines, bottom-aligned above the duration.
        var titleFont = StudioTheme.Sans(13, semibold: true);
        var titleArea = new Rectangle(8, 30, b.Width - 16, 34);
        TextRenderer.DrawText(g, _title, titleFont, titleArea, StudioTheme.Text,
            TextFormatFlags.WordBreak | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl);

        var info = _state == FavoritePadState.Missing ? "Dosya yok" : _duration;
        var infoColor = _state == FavoritePadState.Missing ? StudioTheme.Amber : StudioTheme.TextSecondary;
        StudioTheme.DrawText(g, info, StudioTheme.Mono(11), infoColor, new Rectangle(8, 68, b.Width - 16, 16));

        if (playing)
        {
            var track = new Rectangle(1, b.Height - 3, b.Width - 2, 2);
            using (var back = new SolidBrush(StudioTheme.Blend(StudioTheme.Accent, StudioTheme.Surface, 0.2f)))
                g.FillRectangle(back, track);
            using var fill = new SolidBrush(StudioTheme.Accent);
            g.FillRectangle(fill, track.X, track.Y, (int)(track.Width * Math.Clamp(_progress, 0, 1)), track.Height);
        }
    }
}
