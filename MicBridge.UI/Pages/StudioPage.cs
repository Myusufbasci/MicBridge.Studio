using DevExpress.XtraEditors;
using MicBridge.UI.Controls;
using MicBridge.UI.Forms;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>
/// Stüdyo penceresindeki sayfaların ortak temeli: başlık/alt başlık çizimi, sağ üst düğmeler ve
/// pencerenin güvenli işlem/bildirim yardımcılarına erişim.
/// </summary>
public abstract class StudioPage : XtraUserControl
{
    protected const int PadLeft = 24;
    protected const int PadRight = 16;
    /// <summary>Başlık bloğunun altındaki ilk içerik satırının üst kenarı.</summary>
    protected const int ContentTop = 77;

    private readonly List<StudioButton> _headerButtons = new();
    private string _title;
    private string? _subtitle;

    protected StudioPage(StudioController controller, string title)
    {
        Controller = controller;
        _title = title;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = StudioTheme.Background;
        Dock = DockStyle.Fill;
    }

    protected StudioController Controller { get; }

    protected BaseStudioForm Host => FindForm() as BaseStudioForm
        ?? throw new InvalidOperationException("Sayfa bir stüdyo penceresine yerleştirilmemiş.");

    /// <summary>Sayfa görünür olduğunda çağrılır (verileri tazelemek için).</summary>
    public virtual void OnActivated()
    {
    }

    protected Task RunSafeAsync(Func<Task> action) => Host.RunSafeAsync(action);

    protected string? Subtitle
    {
        get => _subtitle;
        set
        {
            _subtitle = value;
            Invalidate(new Rectangle(0, 0, Width, ContentTop));
        }
    }

    /// <summary>Sağ üst köşeye (sağdan sola sırayla) bir düğme ekler.</summary>
    protected StudioButton AddHeaderButton(string text, string? icon, StudioButtonKind kind, Func<Task> action)
    {
        var button = new StudioButton { Text = text, IconName = icon, Kind = kind }.FitWidth();
        button.Click += async (_, _) => await action();
        _headerButtons.Add(button);
        Controls.Add(button);
        return button;
    }

    protected sealed override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        // XtraUserControl lays out from its own constructor, before this page has its controller.
        if (Controller == null) return;
        int x = Width - PadRight;
        foreach (var button in _headerButtons)
        {
            x -= button.Width;
            button.Location = new Point(x, 29);
            x -= 8;
        }

        LayoutPage();
    }

    /// <summary>Sayfanın kendi denetimlerini yerleştirir (sabit pencere boyutunda bir kez ve yeniden boyutlanınca).</summary>
    protected virtual void LayoutPage()
    {
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        StudioTheme.DrawText(g, _title, StudioTheme.Sans(20, semibold: true), StudioTheme.Text, new Rectangle(PadLeft, 16, 500, 26));
        if (_subtitle != null)
            StudioTheme.DrawText(g, _subtitle, StudioTheme.Sans(12), StudioTheme.TextSecondary, new Rectangle(PadLeft, 44, 600, 17));
    }

    /// <summary>Kart başlığı gibi küçük, büyük harfli soluk etiket.</summary>
    protected static void DrawSectionLabel(Graphics g, string text, int x, int y) =>
        TextRenderer.DrawText(g, text.ToUpper(new System.Globalization.CultureInfo("tr-TR")), StudioTheme.Sans(11, semibold: true),
            new Point(x, y), StudioTheme.TextMuted, TextFormatFlags.NoPadding);
}
