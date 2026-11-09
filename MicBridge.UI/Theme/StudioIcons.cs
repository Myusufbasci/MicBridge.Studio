using System.IO;
using System.Text;
using DevExpress.Utils.Svg;

namespace MicBridge.UI.Theme;

/// <summary>
/// Arayüzün çizgi ikonları (24x24 SVG). İstenen boyut ve renkte bir kez çizilip önbellekte tutulur.
/// </summary>
public static class StudioIcons
{
    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["wave"] = "<path d='M4 10v4M8 6v12M12 3v18M16 7v10M20 10v4'/>",
        ["library"] = "<path d='M9 18V5l12-2v13'/><circle cx='6' cy='18' r='3'/><circle cx='18' cy='16' r='3'/>",
        ["star"] = "<path d='M12 3l2.8 5.7 6.2.9-4.5 4.4 1.1 6.2L12 17.3 6.4 20.2l1.1-6.2L3 9.6l6.2-.9z'/>",
        ["sliders"] = "<path d='M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6'/>",
        ["spark"] = "<path d='M12 3v4M12 17v4M3 12h4M17 12h4M6 6l2.5 2.5M15.5 15.5L18 18M6 18l2.5-2.5M15.5 8.5L18 6'/>",
        ["chart"] = "<path d='M3 3v18h18'/><path d='M7 16v-4M12 16V8M17 16v-7'/>",
        ["gear"] = "<circle cx='12' cy='12' r='3'/><path d='M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z'/>",
        ["search"] = "<circle cx='11' cy='11' r='7'/><path d='M21 21l-4.3-4.3'/>",
        ["play"] = "<path d='M7 4.5v15l12-7.5z'/>",
        ["stop"] = "<rect x='6' y='6' width='12' height='12' rx='1'/>",
        ["mic"] = "<rect x='9' y='3' width='6' height='11' rx='3'/><path d='M5 11a7 7 0 0 0 14 0M12 18v3'/>",
        ["mic-off"] = "<rect x='9' y='3' width='6' height='11' rx='3'/><path d='M5 11a7 7 0 0 0 14 0M12 18v3M3 3l18 18'/>",
        ["speaker"] = "<path d='M11 5L6 9H3v6h3l5 4z'/><path d='M15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13'/>",
        ["duck"] = "<path d='M3 7h6l3 10h9'/><path d='M3 17h3'/>",
        ["expand"] = "<path d='M14 4h6v6M10 20H4v-6M20 4l-7 7M4 20l7-7'/>",
        ["minus"] = "<path d='M5 12h14'/>",
        ["x"] = "<path d='M6 6l12 12M18 6L6 18'/>",
        ["plus"] = "<path d='M12 5v14M5 12h14'/>",
        ["down"] = "<path d='M6 9l6 6 6-6'/>",
        ["sort"] = "<path d='M12 5v14M6 13l6 6 6-6'/>",
        ["sort-up"] = "<path d='M12 19V5M6 11l6-6 6 6'/>",
        ["export"] = "<path d='M12 3v12M7 8l5-5 5 5M5 21h14'/>",
        ["folder"] = "<path d='M3 6a1 1 0 0 1 1-1h5l2 2h9a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z'/>",
        ["edit"] = "<path d='M4 20h4L19 9l-4-4L4 16z'/><path d='M13 7l4 4'/>",
        ["trash"] = "<path d='M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3'/>",
        ["file"] = "<path d='M6 3h8l4 4v14H6z'/><path d='M14 3v4h4'/>"
    };

    private static readonly Dictionary<(string, int, Color, float), Image> Cache = new();

    /// <summary>İkonu verilen piksel boyutunda ve renkte döndürür (önbellekli; dispose edilmemelidir).</summary>
    public static Image Get(string name, int size, Color color, float strokeWidth = 1.6f)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue((name, size, color, strokeWidth), out var cached)) return cached;

            if (!Shapes.TryGetValue(name, out var shape))
                throw new ArgumentException($"Bilinmeyen ikon: {name}", nameof(name));

            var hex = $"#{color.R:x2}{color.G:x2}{color.B:x2}";
            var fill = name is "play" ? hex : "none";
            var svg = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'>" +
                      $"<g fill='{fill}' stroke='{hex}' stroke-width='{strokeWidth.ToString(System.Globalization.CultureInfo.InvariantCulture)}' " +
                      "stroke-linecap='round' stroke-linejoin='round'>" + shape + "</g></svg>";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(svg));
            var image = SvgImage.FromStream(stream).Render(null, size / 24.0);
            Cache[(name, size, color, strokeWidth)] = image;
            return image;
        }
    }

    /// <summary>İkonu bir alanın ortasına çizer.</summary>
    public static void Draw(Graphics g, string name, Rectangle area, int size, Color color, float strokeWidth = 1.6f)
    {
        var image = Get(name, size, color, strokeWidth);
        g.DrawImage(image, area.X + (area.Width - image.Width) / 2, area.Y + (area.Height - image.Height) / 2, image.Width, image.Height);
    }

    /// <summary>Uygulama simgesi: yeşil yuvarlak kare üzerinde dalga çizgileri (tepsi ve pencere simgesi).</summary>
    public static Icon CreateAppIcon(int size = 32)
    {
        using var bitmap = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            StudioTheme.FillBox(g, new Rectangle(0, 0, size, size), StudioTheme.Accent, Color.Empty, size / 5);
            Draw(g, "wave", new Rectangle(0, 0, size, size), (int)(size * 0.7), StudioTheme.OnAccent, 2.6f);
        }

        var handle = bitmap.GetHicon();
        // Clone so the icon owns its data and the GDI handle can be released at once.
        using var temporary = Icon.FromHandle(handle);
        var icon = (Icon)temporary.Clone();
        NativeMethods.DestroyIcon(handle);
        return icon;
    }
}
