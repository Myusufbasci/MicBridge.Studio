using System.ComponentModel;
using DevExpress.XtraEditors;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>Düğme görünümleri: ikincil, vurgulu (birincil), hayalet, tehlike, sekme, seçim kutusu ve açılır çip.</summary>
public enum StudioButtonKind
{
    Secondary,
    Accent,
    Ghost,
    Danger,
    DangerGhost,
    Tab,
    Segment,
    Chip
}

/// <summary>
/// Tema renkleriyle düz (gölgesiz, gradyansız) çizilen DevExpress düğmesi. Tıklama ve klavye davranışı
/// <see cref="SimpleButton"/>'dan gelir; yalnızca görünüm değiştirilir.
/// </summary>
public class StudioButton : SimpleButton
{
    private bool _hover;
    private bool _pressed;
    private StudioButtonKind _kind;
    private string? _icon;
    private string? _badge;
    private string? _subText;
    private string? _prefix;
    private bool _selected;

    public StudioButton()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
        Height = 32;
        Cursor = Cursors.Hand;
        ShowFocusRectangle = DevExpress.Utils.DefaultBoolean.False;
    }

    [DefaultValue(StudioButtonKind.Secondary)]
    public StudioButtonKind Kind { get => _kind; set { _kind = value; Invalidate(); } }

    /// <summary>Metnin solundaki ikon adı (<see cref="StudioIcons"/>).</summary>
    public string? IconName { get => _icon; set { _icon = value; Invalidate(); } }

    public int IconSize { get; set; } = 14;

    /// <summary>Metnin sağındaki küçük sayı/etiket (sekme sayısı gibi).</summary>
    public string? Badge { get => _badge; set { _badge = value; Invalidate(); } }

    /// <summary>Seçim kutusunda ikinci satır.</summary>
    public string? SubText { get => _subText; set { _subText = value; Invalidate(); } }

    /// <summary>Çipte metnin önündeki soluk başlık (örn. "Efekt").</summary>
    public string? Prefix { get => _prefix; set { _prefix = value; Invalidate(); } }

    /// <summary>Sekme ve seçim kutusunda etkin durum.</summary>
    public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }

    /// <summary>Uyarı rengiyle vurgulanmış durum (örn. susturulmuş mikrofon).</summary>
    public bool Warning { get; set; }

    public Font TextFont { get; set; } = StudioTheme.Sans(13, semibold: false);

    /// <summary>Düğmenin çizildiği zemin rengi; boşsa üst kontrolün rengi kullanılır (kart üzerine çizilen düğmeler için).</summary>
    public Color CanvasColor { get; set; } = Color.Empty;

    /// <summary>İçeriğe göre genişliği ayarlar (yatay iç boşluk dahil).</summary>
    public StudioButton FitWidth()
    {
        int padding = Kind is StudioButtonKind.Tab or StudioButtonKind.Secondary or StudioButtonKind.Accent or StudioButtonKind.Danger ? 12 : 8;
        int width = padding * 2;
        if (IconName != null) width += IconSize + (string.IsNullOrEmpty(Text) ? 0 : 8);
        if (!string.IsNullOrEmpty(Text)) width += StudioTheme.MeasureText(Text, EffectiveFont);
        if (Badge != null) width += 6 + StudioTheme.MeasureText(Badge, StudioTheme.Mono(11));
        Width = width;
        return this;
    }

    private Font EffectiveFont => Kind == StudioButtonKind.Accent || Kind == StudioButtonKind.Danger
        ? StudioTheme.Sans(TextFont.Size, semibold: true)
        : TextFont;

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(ParentBackColor());
        var bounds = ClientRectangle;
        var (fill, border, fore) = Colors();
        int radius = Kind is StudioButtonKind.Tab or StudioButtonKind.Segment or StudioButtonKind.Chip or StudioButtonKind.Secondary
            or StudioButtonKind.Accent or StudioButtonKind.Danger or StudioButtonKind.DangerGhost
            ? StudioTheme.RadiusSmall
            : StudioTheme.RadiusXs;
        StudioTheme.FillBox(g, bounds, fill, border, radius);

        if (Kind == StudioButtonKind.Segment)
        {
            PaintSegment(g, bounds, fore);
            return;
        }

        if (Kind == StudioButtonKind.Chip)
        {
            PaintChip(g, bounds);
            return;
        }

        var font = EffectiveFont;
        var badgeFont = StudioTheme.Mono(11);
        int textWidth = string.IsNullOrEmpty(Text) ? 0 : StudioTheme.MeasureText(Text, font);
        int content = textWidth;
        if (IconName != null) content += IconSize + (textWidth > 0 ? 8 : 0);
        if (Badge != null) content += 6 + StudioTheme.MeasureText(Badge, badgeFont);

        int x = bounds.X + Math.Max(0, (bounds.Width - content) / 2);
        if (IconName != null)
        {
            var icon = StudioIcons.Get(IconName, IconSize, fore);
            g.DrawImage(icon, x, bounds.Y + (bounds.Height - icon.Height) / 2, icon.Width, icon.Height);
            x += IconSize + 8;
        }

        if (textWidth > 0)
        {
            StudioTheme.DrawText(g, Text, font, fore, new Rectangle(x, bounds.Y, Math.Min(textWidth + 1, bounds.Right - x), bounds.Height));
            x += textWidth + 6;
        }

        if (Badge != null)
            StudioTheme.DrawText(g, Badge, badgeFont, StudioTheme.TextMuted, new Rectangle(x, bounds.Y, bounds.Right - x, bounds.Height));
    }

    private void PaintSegment(Graphics g, Rectangle bounds, Color fore)
    {
        var top = new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width - 8, 18);
        var bottom = new Rectangle(bounds.X + 4, bounds.Y + 21, bounds.Width - 8, 14);
        StudioTheme.DrawText(g, Text, StudioTheme.Mono(13, semibold: true), Selected ? StudioTheme.AccentText : fore, top, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (SubText != null)
            StudioTheme.DrawText(g, SubText, StudioTheme.Sans(10), StudioTheme.TextMuted, bottom, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void PaintChip(Graphics g, Rectangle bounds)
    {
        int x = bounds.X + 12;
        if (Prefix != null)
        {
            var prefixFont = StudioTheme.Sans(11);
            StudioTheme.DrawText(g, Prefix, prefixFont, StudioTheme.TextMuted, new Rectangle(x, bounds.Y, bounds.Width, bounds.Height));
            x += StudioTheme.MeasureText(Prefix, prefixFont) + 8;
        }

        var chevron = new Rectangle(bounds.Right - 8 - 14, bounds.Y, 14, bounds.Height);
        StudioTheme.DrawText(g, Text, StudioTheme.Sans(12), StudioTheme.Text, new Rectangle(x, bounds.Y, chevron.X - x - 4, bounds.Height));
        StudioIcons.Draw(g, "down", chevron, 14, StudioTheme.TextMuted);
    }

    private (Color Fill, Color Border, Color Fore) Colors()
    {
        if (!Enabled)
            return Kind is StudioButtonKind.Ghost or StudioButtonKind.DangerGhost
                ? (Color.Empty, Color.Empty, StudioTheme.BorderStrong)
                : (StudioTheme.Surface2, StudioTheme.BorderSubtle, StudioTheme.BorderStrong);

        bool hot = _hover || _pressed;
        return Kind switch
        {
            StudioButtonKind.Accent => (hot ? StudioTheme.AccentHover : StudioTheme.Accent, hot ? StudioTheme.AccentHover : StudioTheme.Accent, StudioTheme.OnAccent),
            StudioButtonKind.Ghost => (hot ? StudioTheme.Surface2 : Color.Empty, Color.Empty, Warning ? StudioTheme.Amber : hot ? StudioTheme.Text : StudioTheme.TextSecondary),
            StudioButtonKind.Danger => (hot ? StudioTheme.Blend(StudioTheme.Danger, StudioTheme.Surface, 0.18f) : StudioTheme.DangerSoft, StudioTheme.DangerLine, StudioTheme.DangerText),
            StudioButtonKind.DangerGhost => (hot ? StudioTheme.DangerSoft : Color.Empty, Color.Empty, StudioTheme.DangerText),
            StudioButtonKind.Tab => Selected
                ? (StudioTheme.Surface2, StudioTheme.Border, StudioTheme.Text)
                : (hot ? StudioTheme.Surface2 : Color.Empty, Color.Empty, hot ? StudioTheme.Text : StudioTheme.TextSecondary),
            StudioButtonKind.Segment => Selected
                ? (StudioTheme.AccentSoft, StudioTheme.Accent, StudioTheme.Text)
                : (hot ? StudioTheme.Surface3 : StudioTheme.Surface2, StudioTheme.Border, StudioTheme.Text),
            StudioButtonKind.Chip => (hot ? StudioTheme.Surface3 : StudioTheme.Surface2, StudioTheme.Border, StudioTheme.Text),
            _ => Warning
                ? (StudioTheme.Blend(StudioTheme.Amber, StudioTheme.Surface, 0.12f), StudioTheme.Blend(StudioTheme.Amber, StudioTheme.Surface, 0.4f), StudioTheme.Amber)
                : (hot ? StudioTheme.Surface3 : StudioTheme.Surface2, StudioTheme.Border, StudioTheme.Text)
        };
    }

    private Color ParentBackColor()
    {
        if (!CanvasColor.IsEmpty) return CanvasColor;
        for (var p = Parent; p != null; p = p.Parent)
            if (p.BackColor.A == 255) return p.BackColor;
        return StudioTheme.Surface;
    }
}
