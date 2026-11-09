using DevExpress.XtraEditors;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>Seçili sesin tepe özetini (dalga formu) ince çubuklarla çizen şerit.</summary>
public class WaveformStrip : XtraUserControl
{
    private float[] _peaks = Array.Empty<float>();

    public WaveformStrip()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 48;
    }

    /// <summary>0..1 arası tepe değerleri; boş dizi düz bir çizgi gösterir.</summary>
    public float[] Peaks
    {
        get => _peaks;
        set { _peaks = value ?? Array.Empty<float>(); Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? StudioTheme.Surface);
        StudioTheme.FillBox(g, ClientRectangle, StudioTheme.Surface2, StudioTheme.BorderSubtle, StudioTheme.RadiusSmall);

        var area = Rectangle.Inflate(ClientRectangle, -8, -6);
        using var brush = new SolidBrush(StudioTheme.BorderStrong);
        if (_peaks.Length == 0)
        {
            g.FillRectangle(brush, area.X, area.Y + area.Height / 2, area.Width, 1);
            return;
        }

        const int gap = 2;
        float bar = (area.Width - gap * (_peaks.Length - 1)) / (float)_peaks.Length;
        for (int i = 0; i < _peaks.Length; i++)
        {
            float h = Math.Max(2f, _peaks[i] * area.Height);
            float x = area.X + i * (bar + gap);
            g.FillRectangle(brush, x, area.Y + (area.Height - h) / 2, Math.Max(1f, bar), h);
        }
    }
}
