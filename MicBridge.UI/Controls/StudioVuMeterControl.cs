using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using MicBridge.Core.Theme;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Double-buffered 24-segment hardware-style horizontal LED VU meter with decaying peak hold
/// and right-aligned monospace dB readout.
/// </summary>
public sealed class StudioVuMeterControl : XtraUserControl, IStudioThemeAware
{
    private const int SegmentCount = 24;
    private const int PeakHoldTicks = 12;

    private readonly System.Windows.Forms.Timer _decayTimer;
    private StudioPalette _palette = StudioThemeManager.CurrentPalette;

    private float _currentLevel;
    private float _peakHoldLevel;
    private int _peakHoldCountdown;
    private bool _isClipping;
    private string _labelText = "SEVİYE";

    public string LabelText
    {
        get => _labelText;
        set
        {
            _labelText = value ?? string.Empty;
            Invalidate();
        }
    }

    public StudioVuMeterControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        DoubleBuffered = true;
        Height = 42;
        MinimumSize = new Size(160, 38);
        BackColor = _palette.Surface;

        _decayTimer = new System.Windows.Forms.Timer { Interval = 40 };
        _decayTimer.Tick += OnDecayTick;
        _decayTimer.Start();
    }

    public void UpdateLevel(float peak, float rms, bool isClipping = false)
    {
        var clampedPeak = Math.Clamp(peak, 0f, 1f);
        var clampedRms = Math.Clamp(rms, 0f, 1f);
        var visualLevel = Math.Max(clampedRms * 1.15f, clampedPeak * 0.92f);
        visualLevel = Math.Clamp(visualLevel, 0f, 1f);

        // Smooth rise, responsive fall
        _currentLevel = visualLevel >= _currentLevel
            ? visualLevel
            : (_currentLevel * 0.65f) + (visualLevel * 0.35f);

        if (clampedPeak >= _peakHoldLevel)
        {
            _peakHoldLevel = clampedPeak;
            _peakHoldCountdown = PeakHoldTicks;
        }

        _isClipping = isClipping || clampedPeak >= 0.96f;

        if (!IsDisposed && IsHandleCreated)
        {
            Invalidate();
        }
    }

    public void Reset()
    {
        _currentLevel = 0f;
        _peakHoldLevel = 0f;
        _peakHoldCountdown = 0;
        _isClipping = false;
        Invalidate();
    }

    public void ApplyTheme(StudioPalette palette)
    {
        _palette = palette ?? StudioThemeManager.CurrentPalette;
        BackColor = _palette.Surface;
        Invalidate();
    }

    private void OnDecayTick(object? sender, EventArgs e)
    {
        var dirty = false;

        if (_currentLevel > 0.002f)
        {
            _currentLevel = Math.Max(0f, _currentLevel - 0.035f);
            dirty = true;
        }
        else if (_currentLevel != 0f)
        {
            _currentLevel = 0f;
            dirty = true;
        }

        if (_peakHoldCountdown > 0)
        {
            _peakHoldCountdown--;
        }
        else if (_peakHoldLevel > 0.002f)
        {
            _peakHoldLevel = Math.Max(0f, _peakHoldLevel - 0.025f);
            dirty = true;
        }
        else if (_peakHoldLevel != 0f)
        {
            _peakHoldLevel = 0f;
            _isClipping = false;
            dirty = true;
        }

        if (dirty && !IsDisposed && Visible)
        {
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_palette.Surface);

        var padX = 2;
        var labelHeight = 16;

        // Top row: micro uppercase label + monospace dB readout
        using var labelFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var dbFont = new Font("Consolas", 8.25f, FontStyle.Bold);

        var dbValue = _currentLevel > 0.0005f ? 20.0 * Math.Log10(_currentLevel) : double.NegativeInfinity;
        var dbText = double.IsNegativeInfinity(dbValue) ? "-∞ dB" : $"{dbValue:0.0} dB";

        var dbColor = _isClipping
            ? _palette.Danger
            : _currentLevel > 0.02f
                ? _palette.Accent
                : _palette.Muted;

        TextRenderer.DrawText(
            g,
            _labelText,
            labelFont,
            new Rectangle(padX, 0, Math.Max(40, Width - 74), labelHeight),
            _palette.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(
            g,
            dbText,
            dbFont,
            new Rectangle(Width - 72, 0, 70, labelHeight),
            dbColor,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        // Bottom row: recessed LED trough with 24 crisp rounded segments
        var scale = DeviceDpi > 0 ? DeviceDpi / 96f : 1f;
        var troughRadius = 6f * scale;
        var segRadius = 2f * scale;

        var barTop = labelHeight + 3;
        var barHeight = Math.Max(14, Height - barTop - 3);
        var troughRect = new Rectangle(padX, barTop, Math.Max(20, Width - (padX * 2) - 1), barHeight);

        using (var troughBrush = new SolidBrush(_palette.Background))
        using (var borderPen = new Pen(_palette.Border, 1f))
        {
            FillRoundedRect(g, troughBrush, troughRect, troughRadius);
            DrawRoundedRect(g, borderPen, troughRect, troughRadius);
        }

        var innerX = troughRect.X + 4;
        var innerY = troughRect.Y + 3;
        var innerW = Math.Max(10, troughRect.Width - 8);
        var innerH = Math.Max(6, troughRect.Height - 6);
        const float gap = 2f;
        var segW = Math.Max(2f, (innerW - (gap * (SegmentCount - 1))) / SegmentCount);

        var litCount = (int)Math.Round(_currentLevel * SegmentCount);
        var peakIndex = _peakHoldLevel > 0.01f
            ? Math.Clamp((int)Math.Ceiling(_peakHoldLevel * SegmentCount) - 1, 0, SegmentCount - 1)
            : -1;

        var offColor = _palette.Surface3;

        for (var i = 0; i < SegmentCount; i++)
        {
            var ratio = (i + 1) / (float)SegmentCount;
            var segColor = ratio <= 0.70f
                ? _palette.Accent
                : ratio <= 0.88f
                    ? _palette.Amber
                    : _palette.Danger;

            var isLit = i < litCount;
            var isPeak = i == peakIndex;

            var fillColor = isPeak
                ? StudioPaletteTokens.Blend(Color.White, segColor, 0.25)
                : isLit
                    ? segColor
                    : offColor;

            var x = innerX + (i * (segW + gap));
            var segRect = new RectangleF(x, innerY, segW, innerH);

            using var segBrush = new SolidBrush(fillColor);
            FillRoundedRectF(g, segBrush, segRect, segRadius);
        }
    }

    private static void FillRoundedRect(Graphics g, Brush brush, Rectangle rect, float radius)
    {
        using var path = CreateRoundedPath(rect, radius);
        g.FillPath(brush, path);
    }

    private static void DrawRoundedRect(Graphics g, Pen pen, Rectangle rect, float radius)
    {
        using var path = CreateRoundedPath(rect, radius);
        g.DrawPath(pen, path);
    }

    private static void FillRoundedRectF(Graphics g, Brush brush, RectangleF rect, float radius)
    {
        using var path = CreateRoundedPath(rect, radius);
        g.FillPath(brush, path);
    }

    private static GraphicsPath CreateRoundedPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (d <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _decayTimer.Stop();
            _decayTimer.Tick -= OnDecayTick;
            _decayTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}
