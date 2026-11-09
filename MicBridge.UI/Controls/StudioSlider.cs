using DevExpress.XtraEditors;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// İnce (4 px) çubuk ve küçük tutamaçla çizilen <see cref="TrackBarControl"/>. Değer, tıklanan veya sürüklenen
/// noktaya göre ayarlanır; klavye ve değer olayları DevExpress kontrolünden gelir. Aralık sıfırı içeriyorsa
/// dolgu sıfırdan başlar (EQ gibi çift yönlü değerler için).
/// </summary>
public class StudioSlider : TrackBarControl
{
    private const int KnobSize = 12;
    private bool _dragging;

    public StudioSlider()
    {
        Properties.TickStyle = TickStyle.None;
        Properties.ShowValueToolTip = false;
        Properties.AutoSize = false;
        AutoSize = false;
        Height = 28;
        Cursor = Cursors.Hand;
        ValueChanged += (_, _) => Invalidate();
    }

    public Color FillColor { get; set; } = StudioTheme.TextSecondary;

    /// <summary>Çizim zemini; boşsa üst kontrolün rengi kullanılır (kart üzerine çizilen kaydırıcılar için).</summary>
    public Color CanvasColor { get; set; } = Color.Empty;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackgroundColor());
        var track = TrackRect();
        StudioTheme.FillBox(g, track, StudioTheme.Surface3, Color.Empty, 2);

        int min = Properties.Minimum, max = Properties.Maximum;
        int origin = Math.Clamp(0, min, max);
        int from = XOf(origin), to = XOf(Value);
        if (to != from)
        {
            var fill = Rectangle.FromLTRB(Math.Min(from, to), track.Y, Math.Max(from, to), track.Bottom);
            StudioTheme.FillBox(g, fill, Enabled ? FillColor : StudioTheme.BorderStrong, Color.Empty, 2);
        }

        if (Properties.ReadOnly) return;
        var knob = new Rectangle(to - KnobSize / 2, track.Y + track.Height / 2 - KnobSize / 2, KnobSize, KnobSize);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var border = new SolidBrush(StudioTheme.Surface))
            g.FillEllipse(border, knob);
        using (var face = new SolidBrush(Enabled ? StudioTheme.Text : StudioTheme.TextMuted))
            g.FillEllipse(face, Rectangle.Inflate(knob, -2, -2));
        g.SmoothingMode = smoothing;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || Properties.ReadOnly || !Enabled) return;
        Focus();
        _dragging = true;
        Capture = true;
        SetFromX(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging) SetFromX(e.X);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        Capture = false;
    }

    private Rectangle TrackRect() => new(KnobSize / 2, Height / 2 - 2, Math.Max(1, Width - KnobSize), 4);

    private int XOf(int value)
    {
        var track = TrackRect();
        int range = Math.Max(1, Properties.Maximum - Properties.Minimum);
        return track.X + (int)Math.Round((value - Properties.Minimum) / (double)range * track.Width);
    }

    private void SetFromX(int x)
    {
        var track = TrackRect();
        double t = Math.Clamp((x - track.X) / (double)track.Width, 0, 1);
        Value = Properties.Minimum + (int)Math.Round(t * (Properties.Maximum - Properties.Minimum));
    }

    private Color BackgroundColor()
    {
        if (!CanvasColor.IsEmpty) return CanvasColor;
        for (Control? p = Parent; p != null; p = p.Parent)
            if (p.BackColor.A == 255) return p.BackColor;
        return StudioTheme.Surface;
    }
}
