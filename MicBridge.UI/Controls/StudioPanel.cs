using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Düz dolgulu, 1 px kenarlıklı ve yuvarlak köşeli kap (kart, giriş kutusu, tablo çerçevesi).
/// İsteğe bağlı sol ikon ve sağda küçük kısayol/sayı etiketi çizer.
/// </summary>
public class StudioPanel : PanelControl
{
    private string? _badge;
    private TextEdit? _box;

    public StudioPanel()
    {
        BorderStyle = BorderStyles.NoBorder;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FillColor = StudioTheme.Surface2;
    }

    public Color FillColor
    {
        get => BackColor;
        set { BackColor = value; Invalidate(); }
    }

    public Color BorderColor { get; set; } = StudioTheme.Border;
    public int Radius { get; set; } = StudioTheme.RadiusSmall;
    public bool Dashed { get; set; }
    public string? IconName { get; set; }

    /// <summary>Sağ kenardaki etiket (örn. "Ctrl+F", "48").</summary>
    public string? Badge
    {
        get => _badge;
        set
        {
            _badge = value;
            if (_box != null) LayoutTextBox(_box);
            Invalidate();
        }
    }

    /// <summary>Kutu içine kenarlıksız bir metin kutusu yerleştirir (arama kutusu düzeni).</summary>
    public TextEdit AddTextBox(string prompt)
    {
        var box = new TextEdit();
        box.Properties.BorderStyle = BorderStyles.NoBorder;
        box.Properties.NullValuePrompt = prompt;
        box.Properties.NullValuePromptShowForEmptyValue = true;
        box.Properties.Appearance.BackColor = FillColor;
        box.Properties.Appearance.ForeColor = StudioTheme.Text;
        box.Properties.Appearance.Font = StudioTheme.Sans(13);
        box.Properties.AppearanceFocused.BackColor = FillColor;
        Controls.Add(box);
        _box = box;
        Resize += (_, _) => LayoutTextBox(box);
        LayoutTextBox(box);
        return box;
    }

    private void LayoutTextBox(TextEdit box)
    {
        int left = IconName != null ? 30 : 10;
        int right = Badge != null ? StudioTheme.MeasureText(Badge, StudioTheme.Mono(11)) + 22 : 8;
        box.SetBounds(left, (Height - box.Height) / 2, Math.Max(10, Width - left - right), box.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(OuterBackColor());
        StudioTheme.FillBox(g, ClientRectangle, FillColor, BorderColor, Radius, Dashed);

        if (IconName != null)
            StudioIcons.Draw(g, IconName, new Rectangle(8, 0, 14, Height), 14, StudioTheme.TextMuted);

        if (Badge != null)
        {
            var font = StudioTheme.Mono(11);
            int w = StudioTheme.MeasureText(Badge, font) + 8;
            var kbd = new Rectangle(Width - 8 - w, (Height - 18) / 2, w, 18);
            StudioTheme.FillBox(g, kbd, StudioTheme.Surface, StudioTheme.Border, StudioTheme.RadiusXs);
            StudioTheme.DrawText(g, Badge, font, StudioTheme.TextMuted, kbd, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private Color OuterBackColor()
    {
        for (var p = Parent; p != null; p = p.Parent)
            if (p.BackColor.A == 255) return p.BackColor;
        return StudioTheme.Surface;
    }
}
