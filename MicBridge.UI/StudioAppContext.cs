using DevExpress.XtraBars;
using MicBridge.Business.Input;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Forms;
using MicBridge.UI.Theme;

namespace MicBridge.UI;

/// <summary>
/// Uygulamanın yaşam döngüsü: tepsi simgesi ve menüsü, genel kısayollar, Deck ve Stüdyo pencereleri.
/// Pencereler kapatılınca gizlenir; uygulama yalnızca tepsi menüsündeki "Çıkış" ile kapanır.
/// </summary>
internal sealed class StudioAppContext : ApplicationContext
{
    private const int DeckHotkeyId = 100;
    private const string DeckHotkey = "Ctrl+Shift+M";

    private readonly StudioController _controller;
    private readonly DeckForm _deck;
    private readonly HotkeyWindow _hotkeys = new();
    private readonly NotifyIcon _tray;
    private readonly Icon _trayIcon = StudioIcons.CreateAppIcon(SystemInformation.SmallIconSize.Width);
    private readonly PopupMenu _trayMenu;
    private StudioForm? _studio;
    private bool _exiting;

    public StudioAppContext(AppServices services)
    {
        _controller = new StudioController(services);
        _deck = new DeckForm(_controller);
        _deck.OpenStudioRequested += (_, page) => ShowStudio(page);

        _trayMenu = new PopupMenu(_deck.Bars);
        AddTrayItem("Deck'i Aç", () => _deck.ShowDeck(activate: true));
        AddTrayItem("Stüdyo'yu Aç", () => ShowStudio(null));
        AddTrayItem("Çıkış", Exit, beginGroup: true);

        _tray = new NotifyIcon { Icon = _trayIcon, Text = "MicBridge Studio", Visible = true };
        _tray.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) ToggleDeck(); };
        _tray.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) ShowTrayMenu(); };

        _hotkeys.HotkeyPressed += OnHotkey;
        _hotkeys.ShowDeckRequested += () => _deck.ShowDeck(activate: true);
        RegisterHotkeys();

        services.BackgroundError += (_, ex) => _deck.BeginInvoke(() => Notify($"Kayıt yazılamadı: {Program.DescribeError(ex)}"));
        _controller.EngineError += (_, message) => Notify(message);

        _deck.ShowDeck(activate: false);
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await _deck.RunSafeAsync(_controller.InitializeAsync);
    }

    private void RegisterHotkeys()
    {
        var bindings = new List<HotkeyBinding>();
        bool Register(int id, string chordText, string action)
        {
            bool ok = HotkeyChord.TryParse(chordText, out var chord) && _hotkeys.Register(id, chord);
            bindings.Add(new HotkeyBinding(chordText, action, ok));
            return ok;
        }

        Register(DeckHotkeyId, DeckHotkey, "Deck'i aç / kapat");
        for (int n = 1; n <= SoundboardSlot.MaxSlotNumber; n++)
            Register(n, SoundboardSlot.DefaultHotkeyFor(n), $"Favori {n}");
        _controller.Hotkeys = bindings;

        // Another app holding a chord is not an error worth a dialog; one quiet tray note is enough.
        var taken = bindings.Where(b => !b.Registered).Select(b => b.Chord).ToList();
        if (taken.Count > 0)
            Notify($"Şu kısayollar başka bir uygulamada kullanılıyor: {string.Join(", ", taken)}. Ayarlar sayfasında görebilirsiniz.");
    }

    private void OnHotkey(int id)
    {
        if (id == DeckHotkeyId)
        {
            ToggleDeck();
            return;
        }

        try
        {
            _controller.ToggleFavorite(id);
        }
        catch (MicBridgeException ex)
        {
            // A game has the focus; a tray note does not interrupt it the way a dialog would.
            Notify(ex.UserMessage);
        }
    }

    private void ToggleDeck()
    {
        if (_deck.Visible) _deck.Hide();
        else _deck.ShowDeck(activate: false);
    }

    private void ShowStudio(StudioPageKind? page)
    {
        _studio ??= new StudioForm(_controller);
        if (page is { } kind) _studio.ShowPage(kind);
        if (!_studio.Visible) _studio.Show();
        if (_studio.WindowState == FormWindowState.Minimized) _studio.WindowState = FormWindowState.Normal;
        _studio.Activate();
    }

    private void AddTrayItem(string caption, Action action, bool beginGroup = false)
    {
        var item = new BarButtonItem(_deck.Bars, caption);
        item.ItemClick += (_, _) => action();
        _trayMenu.ItemLinks.Add(item, beginGroup);
    }

    private void ShowTrayMenu()
    {
        // The menu closes on an outside click only when this process owns the foreground.
        NativeMethods.SetForegroundWindow(_deck.Handle);
        _trayMenu.ShowPopup(Cursor.Position);
    }

    private void Notify(string message)
    {
        if (_exiting) return;
        _tray.ShowBalloonTip(5000, "MicBridge Studio", message, ToolTipIcon.Warning);
    }

    private void Exit()
    {
        _exiting = true;
        _controller.StopAll();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _studio?.Dispose();
        _deck.Dispose();
        _trayIcon.Dispose();
        ExitThread();
    }
}
