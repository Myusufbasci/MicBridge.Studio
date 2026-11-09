using System.Drawing.Drawing2D;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace MicBridge.UI.Theme;

/// <summary>
/// Uygulamanın tek görsel sistemi: mat siyah renk paleti, yazı tipleri, boşluk ve köşe yarıçapları.
/// Tüm formlar ve özel çizilen kontroller renk ve yazı tiplerini yalnızca buradan alır.
/// </summary>
public static class StudioTheme
{
    public const string PaletteName = "MicBridge Matte";
    private const string BaseSkin = "The Bezier";

    // Colour tokens.
    public static readonly Color Background = Hex(0x09090b);
    public static readonly Color Surface = Hex(0x111114);
    public static readonly Color Surface2 = Hex(0x18181c);
    public static readonly Color Surface3 = Hex(0x202026);
    public static readonly Color Border = Hex(0x26262c);
    public static readonly Color BorderSubtle = Hex(0x1c1c21);
    public static readonly Color BorderStrong = Hex(0x383842);
    public static readonly Color Text = Hex(0xf4f4f6);
    public static readonly Color TextSecondary = Hex(0xa1a1aa);
    public static readonly Color TextMuted = Hex(0x71717a);
    public static readonly Color Accent = Hex(0x10b981);
    public static readonly Color AccentHover = Hex(0x059669);
    public static readonly Color AccentText = Hex(0x34d399);
    public static readonly Color OnAccent = Hex(0x052e16);
    public static readonly Color AccentSoft = Blend(Accent, Surface, 0.12f);
    public static readonly Color AccentLine = Blend(Accent, Surface, 0.35f);
    public static readonly Color Amber = Hex(0xf59e0b);
    public static readonly Color Danger = Hex(0xef4444);
    public static readonly Color DangerText = Hex(0xf87171);
    public static readonly Color DangerSoft = Blend(Danger, Surface, 0.10f);
    public static readonly Color DangerLine = Blend(Danger, Surface, 0.40f);

    // Spacing scale (px) and corner radii.
    public const int S1 = 4, S2 = 8, S3 = 12, S4 = 16, S6 = 24;
    public const int Radius = 8, RadiusSmall = 6, RadiusXs = 4;

    private static readonly string SansFamily = FirstInstalled("Segoe UI Variable Text", "Segoe UI");
    private static readonly string SansSemiboldFamily = FirstInstalled("Segoe UI Variable Text Semibold", "Segoe UI Semibold");
    private static readonly string MonoFamily = FirstInstalled("Cascadia Mono", "Consolas");
    private static readonly Dictionary<(string, float, FontStyle), Font> Fonts = new();

    /// <summary>Arayüz yazı tipi; boyut piksel cinsindendir (CSS ile aynı ölçü).</summary>
    public static Font Sans(float px, bool semibold = false) => Get(semibold ? SansSemiboldFamily : SansFamily, px, FontStyle.Regular);

    public static Font Mono(float px, bool semibold = false) => Get(MonoFamily, px, semibold ? FontStyle.Bold : FontStyle.Regular);

    /// <summary>Koyu vektör kaplamayı özel paletle etkinleştirir; uygulama açılırken bir kez çağrılır.</summary>
    public static void Apply()
    {
        WindowsFormsSettings.DefaultFont = Sans(13);
        // Thin overlay scroll bars that appear on hover, instead of classic wide bars.
        WindowsFormsSettings.ScrollUIMode = ScrollUIMode.Fluent;
        UserLookAndFeel.Default.SetSkinStyle(BaseSkin);

        var skin = CommonSkins.GetSkin(UserLookAndFeel.Default);
        var palette = new SvgPalette();
        void Set(string name, Color color) => palette.Colors.Add(new SvgColor(name, color));
        Set("Paint", Surface);
        Set("Paint High", Surface2);
        Set("Paint Shadow", Surface3);
        Set("Paint Deep Shadow", Border);
        Set("Brush", Text);
        Set("Brush High", Text);
        Set("Brush Light", TextMuted);
        Set("Brush Major", Border);
        Set("Brush Minor", BorderSubtle);
        Set("Accent Paint", Accent);
        Set("Accent Paint Light", AccentSoft);
        Set("Accent Brush", OnAccent);
        Set("Accent Brush Light", AccentText);
        Set("Key Paint", Surface);
        Set("Key Brush", Text);
        Set("Key Brush Light", TextMuted);
        Set("Red", Danger);
        Set("Green", Accent);
        Set("Blue", TextSecondary);
        Set("Yellow", Amber);
        Set("Purple", TextSecondary);
        Set("Black", TextSecondary);
        Set("Gray", TextMuted);
        Set("White", Surface);

        var key = skin.CustomSvgPalettes.Keys.Cast<SvgPaletteKey>().FirstOrDefault(k => k.Name == PaletteName)
                  ?? new SvgPaletteKey(skin.CustomSvgPalettes.Count, PaletteName);
        skin.CustomSvgPalettes[key] = palette;
        UserLookAndFeel.Default.SetSkinStyle(BaseSkin, PaletteName);
    }

    public static Color Blend(Color top, Color bottom, float alpha) => Color.FromArgb(
        (int)Math.Round(top.R * alpha + bottom.R * (1 - alpha)),
        (int)Math.Round(top.G * alpha + bottom.G * (1 - alpha)),
        (int)Math.Round(top.B * alpha + bottom.B * (1 - alpha)));

    /// <summary>Kenarları yarım piksel içeride, köşeleri yuvarlatılmış dikdörtgen yolu.</summary>
    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Dolgu ve 1 px kenarlıkla yuvarlak köşeli kutu çizer; renk boşsa o kısım atlanır.</summary>
    public static void FillBox(Graphics g, Rectangle bounds, Color fill, Color border, int radius, bool dashed = false)
    {
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
        using var path = RoundedRect(rect, radius);
        if (!fill.IsEmpty)
        {
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
        }

        if (!border.IsEmpty)
        {
            using var pen = new Pen(border, 1f);
            if (dashed) pen.DashPattern = new[] { 4f, 3f };
            g.DrawPath(pen, path);
        }

        g.SmoothingMode = smoothing;
    }

    /// <summary>Tek satır metin çizer (GDI, ClearType); taşan metin üç noktayla kısaltılır.</summary>
    public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle bounds,
        TextFormatFlags align = TextFormatFlags.Left | TextFormatFlags.VerticalCenter)
    {
        TextRenderer.DrawText(g, text, font, bounds, color,
            align | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    public static int MeasureText(string text, Font font) =>
        TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;

    /// <summary>"0:07" biçiminde süre.</summary>
    public static string FormatDuration(double seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, Math.Round(seconds)));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }

    /// <summary>Ducking miktarını mikrofonda kalan seviyenin desibel değeri olarak gösterir (örn. %75 → "−12").</summary>
    public static string FormatDucking(int amountPercent)
    {
        double remaining = 1.0 - amountPercent / 100.0;
        return remaining <= 0.001 ? "−∞" : amountPercent == 0 ? "0" : $"−{Math.Round(-20 * Math.Log10(remaining)):0}";
    }

    /// <summary>"412 KB" / "3.9 MB" biçiminde dosya boyutu.</summary>
    public static string FormatSize(long kilobytes) =>
        kilobytes >= 1024 ? $"{kilobytes / 1024.0:0.0} MB".Replace(',', '.') : $"{kilobytes} KB";

    private static Font Get(string family, float px, FontStyle style)
    {
        lock (Fonts)
        {
            if (!Fonts.TryGetValue((family, px, style), out var font))
                Fonts[(family, px, style)] = font = new Font(family, px, style, GraphicsUnit.Pixel);
            return font;
        }
    }

    private static string FirstInstalled(params string[] families)
    {
        using var installed = new System.Drawing.Text.InstalledFontCollection();
        var names = installed.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return families.FirstOrDefault(names.Contains) ?? families[^1];
    }

    private static Color Hex(int rgb) => Color.FromArgb((rgb >> 16) & 0xff, (rgb >> 8) & 0xff, rgb & 0xff);
}
