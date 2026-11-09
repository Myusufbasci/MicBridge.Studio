using DevExpress.Utils.Drawing;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using MicBridge.Core.Entities;
using MicBridge.UI.Pages;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>Stüdyo penceresinin sayfaları.</summary>
public enum StudioPageKind
{
    Library,
    Favorites,
    Presets,
    Ai,
    Reports,
    Settings
}

/// <summary>
/// Yönetim penceresi (sabit 1100x680): solda AccordionControl gezinmesi, sağda sayfalar. Kütüphane, favoriler,
/// ses efektleri, AI asistanı, raporlar ve ayarlar burada. Kapatılınca gizlenir; uygulama tepside çalışmaya devam eder.
/// </summary>
public sealed class StudioForm : BaseStudioForm
{
    private const int NavWidth = 192;

    private readonly StudioController _controller;
    private readonly AccordionControl _mainNav = new();
    private readonly AccordionControl _settingsNav = new();
    private readonly PanelControl _navPanel = new();
    private readonly NavigationFrame _frame = new() { Dock = DockStyle.Fill };
    private readonly Dictionary<StudioPageKind, (NavigationPage Page, StudioPage Content, AccordionControlElement Element)> _pages = new();
    private Rectangle _statusBounds;

    public StudioForm(StudioController controller)
    {
        _controller = controller;
        Text = "MicBridge Studio";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1100, 680);
        BackColor = StudioTheme.Background;

        var library = new LibraryPage(controller);
        BuildNavigation();
        AddPage(StudioPageKind.Library, "Kütüphane", "library", library, _mainNav);
        AddPage(StudioPageKind.Favorites, "Favoriler", "star", new FavoritesPage(controller), _mainNav);
        AddPage(StudioPageKind.Presets, "Ses Efektleri", "sliders", new PresetsPage(controller), _mainNav);
        AddPage(StudioPageKind.Ai, "AI Asistanı", "spark", new AiPage(controller, library.SuggestTagsAsync), _mainNav);
        AddPage(StudioPageKind.Reports, "Raporlar", "chart", new ReportsPage(controller), _mainNav);
        AddPage(StudioPageKind.Settings, "Ayarlar", "gear", new SettingsPage(controller), _settingsNav);

        Controls.Add(_frame);
        Controls.Add(_navPanel);

        controller.LibraryChanged += (_, _) => RefreshCounts();
        controller.FavoritesChanged += (_, _) => RefreshCounts();
        controller.PresetsChanged += (_, _) => RefreshCounts();
        controller.RouteChanged += (_, _) => _navPanel.Invalidate();
        RefreshCounts();
        ShowPage(StudioPageKind.Library);
    }

    public void ShowPage(StudioPageKind kind)
    {
        var (page, content, element) = _pages[kind];
        _frame.SelectedPage = page;
        _mainNav.SelectedElement = element.AccordionControl == _mainNav ? element : null;
        _settingsNav.SelectedElement = element.AccordionControl == _settingsNav ? element : null;
        _mainNav.Invalidate();
        _settingsNav.Invalidate();
        content.OnActivated();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnFormClosing(e);
    }

    // ---------------------------------------------------------------- navigation

    private void BuildNavigation()
    {
        _navPanel.Dock = DockStyle.Left;
        _navPanel.Width = NavWidth;
        _navPanel.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _navPanel.BackColor = StudioTheme.Surface;
        _navPanel.Padding = new Padding(0, 36, 1, 48);
        _navPanel.Paint += PaintNavPanel;
        _navPanel.MouseMove += (_, e) =>
            _navPanel.Cursor = _controller.OutputProblem != null && _statusBounds.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        _navPanel.MouseUp += (_, e) =>
        {
            if (_controller.OutputProblem != null && _statusBounds.Contains(e.Location)) ShowPage(StudioPageKind.Settings);
        };

        foreach (var nav in new[] { _mainNav, _settingsNav })
        {
            nav.ViewType = AccordionControlViewType.Standard;
            nav.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            nav.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Hidden;
            nav.ItemHeight = 32;
            nav.DistanceBetweenRootGroups = 2;
            nav.ShowFilterControl = ShowFilterControl.Never;
            nav.AllowItemSelection = true;
            nav.Appearance.AccordionControl.BackColor = StudioTheme.Surface;
            nav.CustomDrawElement += DrawElement;
            nav.ElementClick += (_, e) =>
            {
                var kind = _pages.First(p => p.Value.Element == e.Element).Key;
                ShowPage(kind);
                e.Handled = true;
            };
        }

        _mainNav.Dock = DockStyle.Fill;
        _settingsNav.Dock = DockStyle.Bottom;
        _settingsNav.Height = 34;
        _navPanel.Controls.Add(_mainNav);
        _navPanel.Controls.Add(_settingsNav);
    }

    private void AddPage(StudioPageKind kind, string caption, string icon, StudioPage content, AccordionControl nav)
    {
        var element = new AccordionControlElement(ElementStyle.Item) { Text = caption, Tag = icon, Height = 32 };
        nav.Elements.Add(element);
        var page = new NavigationPage { Caption = caption, BackColor = StudioTheme.Background };
        page.Controls.Add(content);
        _frame.Pages.Add(page);
        _pages[kind] = (page, content, element);
    }

    private void RefreshCounts()
    {
        Count(StudioPageKind.Library, _controller.Tracks.Count.ToString());
        Count(StudioPageKind.Favorites, $"{_controller.AssignedFavoriteCount}/{SoundboardSlot.MaxSlotNumber}");
        Count(StudioPageKind.Presets, _controller.Presets.Count.ToString());
        _mainNav.Invalidate();
    }

    private readonly Dictionary<StudioPageKind, string> _counts = new();

    private void Count(StudioPageKind kind, string text) => _counts[kind] = text;

    private void DrawElement(object? sender, CustomDrawElementEventArgs e)
    {
        e.Handled = true;
        var g = e.Cache.Graphics;
        var nav = (AccordionControl)sender!;
        var bounds = e.ObjectInfo.HeaderBounds;
        using (var back = new SolidBrush(StudioTheme.Surface)) g.FillRectangle(back, bounds);

        var row = new Rectangle(bounds.X + 8, bounds.Y + 1, bounds.Width - 16, 32);
        bool on = nav.SelectedElement == e.Element;
        bool hot = e.ObjectInfo.State == ObjectState.Hot;
        if (on || hot)
            StudioTheme.FillBox(g, row, on ? StudioTheme.Surface3 : StudioTheme.Surface2, Color.Empty, StudioTheme.RadiusSmall);
        if (on)
            using (var accent = new SolidBrush(StudioTheme.Accent)) g.FillRectangle(accent, bounds.X, row.Y + 8, 2, 16);

        var icon = (string)e.Element.Tag;
        StudioIcons.Draw(g, icon, new Rectangle(row.X + 8, row.Y, 16, row.Height), 16, on ? StudioTheme.Accent : StudioTheme.TextSecondary);
        StudioTheme.DrawText(g, e.Element.Text, StudioTheme.Sans(13), on ? StudioTheme.Text : StudioTheme.TextSecondary, new Rectangle(row.X + 36, row.Y, row.Width - 80, row.Height));

        var kind = _pages.First(p => p.Value.Element == e.Element).Key;
        if (_counts.TryGetValue(kind, out var count))
            StudioTheme.DrawText(g, count, StudioTheme.Mono(11), StudioTheme.TextMuted, new Rectangle(row.X, row.Y, row.Width - 8, row.Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private void PaintNavPanel(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var line = new Pen(StudioTheme.Border)) g.DrawLine(line, _navPanel.Width - 1, 0, _navPanel.Width - 1, _navPanel.Height);
        TextRenderer.DrawText(g, "YÖNETİM", StudioTheme.Sans(11, semibold: true), new Point(16, 16), StudioTheme.TextMuted, TextFormatFlags.NoPadding);

        // Output route: one plain muted line when fine; amber only when there is a problem.
        var problem = _controller.OutputProblem;
        var text = problem ?? $"{_controller.OutputName} · 48 kHz";
        var font = StudioTheme.Sans(12);
        int top = _navPanel.Height - 16 - 18;
        _statusBounds = new Rectangle(16, top, _navPanel.Width - 32, 18);
        StudioTheme.DrawText(g, text, font, problem != null ? StudioTheme.Amber : StudioTheme.TextMuted, _statusBounds);
    }
}
