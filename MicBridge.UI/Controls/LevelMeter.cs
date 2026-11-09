using DevExpress.XtraEditors;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// İnce yatay VU metre (<see cref="ProgressBarControl"/>). 0-100 konum desibel ölçeğidir; yeşil bölge normal,
/// sarı bölge yüksek, kırmızı bölge tepe/kırpılma seviyesidir.
/// </summary>
public class LevelMeter : ProgressBarControl
{
    public const int WarnFrom = 75;
    public const int PeakFrom = 92;
    private const double FloorDb = -60.0;

    public LevelMeter()
    {
        Properties.Minimum = 0;
        Properties.Maximum = 100;
        Properties.ShowTitle = false;
        Height = 4;
    }

    /// <summary>Tepe değerini (0..1) desibel ölçeğinde konuma çevirir; sessiz konuşma da görünür kalır.</summary>
    public static int ToPosition(float peak)
    {
        if (peak <= 0f) return 0;
        double db = 20.0 * Math.Log10(peak);
        return (int)Math.Clamp((db - FloorDb) / -FloorDb * 100.0, 0, 100);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var bounds = ClientRectangle;
        g.Clear(Parent?.BackColor ?? StudioTheme.Surface);
        StudioTheme.FillBox(g, bounds, StudioTheme.Surface3, Color.Empty, 2);

        int level = Position;
        Segment(g, bounds, 0, Math.Min(level, WarnFrom), StudioTheme.Accent);
        if (level > WarnFrom) Segment(g, bounds, WarnFrom, Math.Min(level, PeakFrom), StudioTheme.Amber);
        if (level > PeakFrom) Segment(g, bounds, PeakFrom, level, StudioTheme.Danger);
    }

    // 1 px gaps keep the three zones readable without gradients.
    private static void Segment(Graphics g, Rectangle bounds, int from, int to, Color color)
    {
        if (to <= from) return;
        int x1 = bounds.X + bounds.Width * from / 100 + (from > 0 ? 1 : 0);
        int x2 = bounds.X + bounds.Width * to / 100;
        if (x2 <= x1) return;
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, x1, bounds.Y, x2 - x1, bounds.Height);
    }
}
