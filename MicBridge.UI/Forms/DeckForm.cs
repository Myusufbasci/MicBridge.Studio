using DevExpress.XtraBars;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Controls;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>
/// Uygulamanın ana yüzü: görev çubuğunun hemen üstünde duran küçük, her zaman üstte pencere. Üç favori,
/// tek tıkla çalınan kütüphane listesi ve mikser burada. Gösterilirken oyunun odağını almaz (Xbox Game Bar
/// yaklaşımı: DLL enjeksiyonu veya grafik kancası yok); yalnızca kullanıcı tıklayınca etkinleşir.
/// Kapatma düğmesi pencereyi tepsiye gizler.
/// </summary>
public sealed class DeckForm : BaseStudioForm
{
    private const int DeckWidth = 380;
    private const int DeckHeight = 600;
    private const int HeadHeight = 40;
    private const int FavoritesBottom = 185;
    private const int MixTop = 415;
    private const int SliderX = 120;
    private const int SliderWidth = 208;

    private readonly StudioController _controller;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 40 };
    private readonly FavoritePad[] _pads = new FavoritePad[SoundboardSlot.MaxSlotNumber];
    private readonly StudioPanel _search = new() { IconName = "search" };
    private readonly TrackListControl _list = new();
    private readonly StudioButton _mute = new() { Kind = StudioButtonKind.Secondary, IconName = "mic", Size = new Size(28, 28) };
    private readonly StudioSlider _micSlider = new() { Width = SliderWidth };
    private readonly StudioSlider _duckSlider = new() { Width = SliderWidth };
    private readonly StudioSlider _masterSlider = new() { Width = SliderWidth };
    private readonly LevelMeter _micMeter = new() { Width = SliderWidth };
    private readonly LevelMeter _masterMeter = new() { Width = SliderWidth };
    private readonly StudioButton _preset = new() { Kind = StudioButtonKind.Chip, Prefix = "Efekt", Height = 32 };
    private readonly StudioButton _panic = new() { Kind = StudioButtonKind.Danger, IconName = "stop", Text = "Tümünü Durdur", Height = 32 };
    private readonly BarManager _bars;
    private readonly PopupMenu _padMenu;
    private readonly PopupMenu _presetMenu;
    private Rectangle _statusBounds;
    private int _menuSlot;
    private bool _syncing;

    public DeckForm(StudioController controller)
    {
        _controller = controller;
        Text = "MicBridge";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        ClientSize = new Size(DeckWidth, DeckHeight);
        BackColor = StudioTheme.Surface;
        DoubleBuffered = true;

        _bars = new BarManager { Form = this };
        _padMenu = new PopupMenu(_bars);
        _presetMenu = new PopupMenu(_bars);

        BuildHeader();
        BuildFavorites();
        BuildLibrary();
        BuildMixer();

        _timer.Tick += (_, _) => Tick();
        _controller.FavoritesChanged += (_, _) => RefreshPads();
        _controller.LibraryChanged += (_, _) => ApplySearch();
        _controller.PresetsChanged += (_, _) => _preset.Text = _controller.ActivePreset?.PresetName ?? "Yok";
        _controller.RouteChanged += (_, _) => Invalidate(new Rectangle(0, 0, DeckWidth, HeadHeight));
        _controller.MixerChanged += (_, _) => SyncMixer();
        _preset.Text = "Yok";
        SyncMixer();
    }

    /// <summary>Deck'in menü yöneticisi; tepsi menüsü de bunu kullanır (bir formda tek BarManager olur).</summary>
    internal BarManager Bars => _bars;

    /// <summary>Stüdyo penceresinin açılması istendi (null: varsayılan sayfa).</summary>
    public event EventHandler<StudioPageKind?>? OpenStudioRequested;

    /// <summary>Deck'i ekranın sağ altına, görev çubuğunun üstüne yerleştirip gösterir.</summary>
    public void ShowDeck(bool activate)
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? SystemInformation.WorkingArea;
        Location = new Point(area.Right - DeckWidth - 12, area.Bottom - DeckHeight - 12);
        if (!Visible) Show();
        if (activate)
        {
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST;
            cp.ClassStyle |= NativeMethods.CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        // WS_EX_NOACTIVATE keeps the game focused while the deck appears; a real click still activates it.
        if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            NativeMethods.SetForegroundWindow(Handle);
            m.Result = (IntPtr)NativeMethods.MA_ACTIVATE;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        // Meters only refresh while someone can see them.
        _timer.Enabled = Visible;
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

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Hide();
    }

    // ---------------------------------------------------------------- layout

    private void BuildHeader()
    {
        var studio = new StudioButton { Kind = StudioButtonKind.Ghost, IconName = "expand", Bounds = new Rectangle(308, 6, 28, 28), ToolTip = "Stüdyoyu aç" };
        var hide = new StudioButton { Kind = StudioButtonKind.Ghost, IconName = "minus", Bounds = new Rectangle(344, 6, 28, 28), ToolTip = "Gizle" };
        studio.Click += (_, _) => OpenStudioRequested?.Invoke(this, null);
        hide.Click += (_, _) => Hide();
        Controls.AddRange(new Control[] { studio, hide });
    }

    private void BuildFavorites()
    {
        int x = 12;
        for (int i = 0; i < _pads.Length; i++)
        {
            int number = i + 1;
            int width = i == _pads.Length - 1 ? DeckWidth - 12 - x : 113;
            var pad = new FavoritePad(number, SoundboardSlot.DefaultHotkeyFor(number)) { Bounds = new Rectangle(x, 77, width, 96) };
            pad.MouseUp += (_, e) => OnPadMouseUp(number, e);
            _pads[i] = pad;
            Controls.Add(pad);
            x += width + 8;
        }

        var assign = new BarButtonItem(_bars, "Ses Ata...");
        var clear = new BarButtonItem(_bars, "Favoriyi Boşalt");
        var settings = new BarButtonItem(_bars, "Ayarlar...");
        assign.ItemClick += async (_, _) => await AssignAsync(_menuSlot);
        clear.ItemClick += async (_, _) => await RunSafeAsync(() => _controller.ClearFavoriteAsync(_menuSlot));
        settings.ItemClick += async (_, _) => await EditSettingsAsync(_menuSlot);
        _padMenu.ItemLinks.AddRange(new BarItem[] { assign, clear, settings });
    }

    private void BuildLibrary()
    {
        _search.Bounds = new Rectangle(12, 198, DeckWidth - 24, 32);
        var box = _search.AddTextBox("Kütüphanede ara");
        box.EditValueChanged += (_, _) => ApplySearch();

        _list.Bounds = new Rectangle(12, 238, DeckWidth - 24, MixTop - 8 - 238);
        _list.IsPlaying = id => _controller.Engine.IsTrackPlaying(id);
        _list.TrackClicked += async (_, track) => await RunSafeAsync(() => _controller.ToggleTrackAsync(track));
        Controls.AddRange(new Control[] { _search, _list });
    }

    private void BuildMixer()
    {
        int y = MixTop + 12;
        _mute.Location = new Point(12, y);
        _mute.ToolTip = "Mikrofonu sustur";
        _mute.Click += (_, _) => _controller.MicrophoneMuted = !_controller.MicrophoneMuted;
        _micSlider.Location = new Point(SliderX, y);
        _micMeter.Location = new Point(SliderX, y + 32);
        y += 44;
        _duckSlider.Location = new Point(SliderX, y);
        y += 36;
        _masterSlider.Location = new Point(SliderX, y);
        _masterMeter.Location = new Point(SliderX, y + 32);

        foreach (var slider in new[] { _micSlider, _duckSlider, _masterSlider })
        {
            slider.Properties.Minimum = 0;
            slider.Properties.Maximum = 100;
        }

        _micSlider.ValueChanged += (_, _) => { if (!_syncing) _controller.MicrophoneVolume = _micSlider.Value / 100f; };
        _duckSlider.ValueChanged += (_, _) => { if (!_syncing) _controller.DuckingAmount = _duckSlider.Value / 100f; };
        _masterSlider.ValueChanged += (_, _) => { if (!_syncing) _controller.MasterVolume = _masterSlider.Value / 100f; };

        _panic.FitWidth();
        _panic.Location = new Point(DeckWidth - 12 - _panic.Width, DeckHeight - 12 - 32);
        _panic.Click += (_, _) => _controller.StopAll();
        _preset.Bounds = new Rectangle(12, _panic.Top, _panic.Left - 8 - 12, 32);
        _preset.Click += (_, _) => ShowPresetMenu();

        Controls.AddRange(new Control[] { _mute, _micSlider, _micMeter, _duckSlider, _masterSlider, _masterMeter, _preset, _panic });
    }

    // ---------------------------------------------------------------- painting

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        using (var subtle = new Pen(StudioTheme.BorderSubtle))
        {
            g.DrawLine(subtle, 0, HeadHeight, DeckWidth, HeadHeight);
            g.DrawLine(subtle, 0, FavoritesBottom, DeckWidth, FavoritesBottom);
        }

        using (var border = new Pen(StudioTheme.Border))
        {
            g.DrawLine(border, 0, MixTop, DeckWidth, MixTop);
            g.DrawRectangle(border, 0, 0, DeckWidth - 1, DeckHeight - 1);
        }

        // Title row: mark, name and the output route (muted when fine, amber only on a problem).
        StudioTheme.FillBox(g, new Rectangle(12, 10, 20, 20), StudioTheme.Accent, Color.Empty, StudioTheme.RadiusXs);
        StudioIcons.Draw(g, "wave", new Rectangle(12, 10, 20, 20), 12, StudioTheme.OnAccent, 2.2f);
        var titleFont = StudioTheme.Sans(13, semibold: true);
        StudioTheme.DrawText(g, "MicBridge", titleFont, StudioTheme.Text, new Rectangle(40, 0, 100, HeadHeight));
        int x = 40 + StudioTheme.MeasureText("MicBridge", titleFont) + 12;
        var problem = _controller.OutputProblem;
        var statusText = problem ?? _controller.OutputName;
        var statusColor = problem != null ? StudioTheme.Amber : StudioTheme.TextMuted;
        var statusFont = StudioTheme.Sans(12);
        StudioIcons.Draw(g, "speaker", new Rectangle(x, 0, 14, HeadHeight), 14, statusColor);
        int textWidth = Math.Min(StudioTheme.MeasureText(statusText, statusFont), 300 - x - 20);
        StudioTheme.DrawText(g, statusText, statusFont, statusColor, new Rectangle(x + 20, 0, textWidth + 2, HeadHeight));
        _statusBounds = new Rectangle(x, 8, textWidth + 22, 24);

        DrawLabel(g, "Favoriler", 12, 53);

        int y = MixTop + 12;
        DrawMixLabel(g, "Mikrofon", $"{_micSlider.Value}", y, null);
        y += 44;
        DrawMixLabel(g, "Ducking", StudioTheme.FormatDucking(_duckSlider.Value), y, "duck");
        y += 36;
        DrawMixLabel(g, "Master", $"{_masterSlider.Value}", y, "speaker");
    }

    private static void DrawLabel(Graphics g, string text, int x, int y)
    {
        var font = StudioTheme.Sans(11, semibold: true);
        TextRenderer.DrawText(g, text.ToUpper(new System.Globalization.CultureInfo("tr-TR")), font, new Point(x, y), StudioTheme.TextMuted, TextFormatFlags.NoPadding);
    }

    private static void DrawMixLabel(Graphics g, string name, string value, int y, string? icon)
    {
        if (icon != null)
            StudioIcons.Draw(g, icon, new Rectangle(12, y, 28, 28), 14, StudioTheme.TextMuted);
        StudioTheme.DrawText(g, name, StudioTheme.Sans(12), StudioTheme.TextSecondary, new Rectangle(48, y, 64, 28));
        StudioTheme.DrawText(g, value, StudioTheme.Mono(11), StudioTheme.TextMuted, new Rectangle(336, y, 32, 28), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = _controller.OutputProblem != null && _statusBounds.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && _controller.OutputProblem != null && _statusBounds.Contains(e.Location))
            OpenStudioRequested?.Invoke(this, StudioPageKind.Settings);
    }

    // ---------------------------------------------------------------- behaviour

    private void Tick()
    {
        var engine = _controller.Engine;
        _micMeter.Position = LevelMeter.ToPosition(engine.GetInputMeter());
        _masterMeter.Position = LevelMeter.ToPosition(engine.GetOutputMeter());
        RefreshPads();
        _list.RefreshPlaying();
    }

    private void RefreshPads()
    {
        foreach (var pad in _pads)
        {
            var slot = _controller.GetFavorite(pad.SlotNumber);
            if (slot is not { IsAssigned: true })
            {
                pad.Show(FavoritePadState.Empty, string.Empty, string.Empty, 0);
                continue;
            }

            var title = slot.AudioTrack?.Title ?? $"Ses #{slot.AudioTrackId}";
            double total = slot.AudioTrack?.DurationSeconds ?? 0;
            if (_controller.IsFavoriteMissing(pad.SlotNumber))
            {
                pad.Show(FavoritePadState.Missing, title, string.Empty, 0);
                continue;
            }

            if (_controller.Engine.IsSlotPlaying(pad.SlotNumber))
            {
                double position = _controller.Engine.GetSlotPosition(pad.SlotNumber).TotalSeconds;
                if (total > 0) position %= total;
                pad.Show(FavoritePadState.Playing, title,
                    $"{StudioTheme.FormatDuration(Math.Floor(position))} / {StudioTheme.FormatDuration(total)}", total > 0 ? position / total : 0);
            }
            else
            {
                pad.Show(FavoritePadState.Ready, title, StudioTheme.FormatDuration(total), 0);
            }
        }
    }

    private async void OnPadMouseUp(int slotNumber, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            _menuSlot = slotNumber;
            bool assigned = _controller.GetFavorite(slotNumber)?.IsAssigned == true;
            foreach (BarItemLink link in _padMenu.ItemLinks)
                link.Item.Enabled = assigned || link.Item.Caption == "Ses Ata...";
            _padMenu.ShowPopup(MousePosition);
            return;
        }

        if (e.Button != MouseButtons.Left) return;
        try
        {
            if (!_controller.ToggleFavorite(slotNumber))
                await AssignAsync(slotNumber);
        }
        catch (MicBridgeException ex)
        {
            ShowWarning($"{ex.UserMessage}\n\nDosyayı geri yükleyin veya bu favoriye başka bir ses atayın.");
        }
    }

    private Task AssignAsync(int slotNumber) => RunSafeAsync(async () =>
    {
        if (_controller.Tracks.Count == 0)
        {
            ShowInfo("Kütüphanede henüz ses yok. Stüdyo penceresinden ses ekleyin.");
            return;
        }

        var current = _controller.GetFavorite(slotNumber)?.AudioTrackId;
        using var dialog = new TrackPickerDialog(slotNumber, _controller.Tracks, current);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedTrackId is not int trackId || trackId == current) return;
        await _controller.AssignFavoriteAsync(slotNumber, trackId);
    });

    private Task EditSettingsAsync(int slotNumber) => RunSafeAsync(async () =>
    {
        if (_controller.GetFavorite(slotNumber) is not { } slot) return;
        using var dialog = new SlotSettingsDialog(slot);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await _controller.SaveFavoriteSettingsAsync(slotNumber, dialog.Volume, dialog.TriggersDucking, dialog.Loop);
    });

    private void ApplySearch()
    {
        var text = _search.Controls.OfType<DevExpress.XtraEditors.TextEdit>().First().Text.Trim().TrimStart('#');
        var items = text.Length == 0
            ? _controller.Tracks
            : _controller.Tracks.Where(t => Matches(t, text)).ToList();
        _search.Badge = items.Count.ToString();
        _list.SetItems(items);
    }

    /// <summary>Başlık, kategori veya etiket eşleşmesi (Türkçe harflerde büyük/küçük harf duyarsız).</summary>
    public static bool Matches(AudioTrack track, string term) =>
        track.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase)
        || (track.Category?.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase) ?? false)
        || track.Tags.Any(t => t.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase));

    private void ShowPresetMenu()
    {
        _presetMenu.ItemLinks.Clear();
        void Add(string caption, VoicePreset? preset)
        {
            var item = new BarCheckItem(_bars, ReferenceEquals(preset, _controller.ActivePreset) || (preset?.Id > 0 && preset.Id == _controller.ActivePreset?.Id)) { Caption = caption };
            item.ItemClick += (_, _) => _controller.ApplyPreset(preset);
            _presetMenu.ItemLinks.Add(item);
        }

        Add("Efekt yok", null);
        foreach (var preset in _controller.Presets) Add(preset.PresetName, preset);
        if (_controller.ActivePreset is { Id: 0 } unsaved) Add($"{unsaved.PresetName} (kaydedilmedi)", unsaved);
        _presetMenu.ShowPopup(_preset.PointToScreen(new Point(0, _preset.Height + 4)));
    }

    private void SyncMixer()
    {
        _syncing = true;
        try
        {
            _micSlider.Value = (int)Math.Round(_controller.MicrophoneVolume * 100);
            _duckSlider.Value = (int)Math.Round(_controller.DuckingAmount * 100);
            _masterSlider.Value = (int)Math.Round(_controller.MasterVolume * 100);
        }
        finally
        {
            _syncing = false;
        }

        bool muted = _controller.MicrophoneMuted;
        _mute.IconName = muted ? "mic-off" : "mic";
        _mute.Warning = muted;
        _mute.ToolTip = muted ? "Mikrofonun sesini aç" : "Mikrofonu sustur";
        Invalidate(new Rectangle(0, MixTop, DeckWidth, DeckHeight - MixTop));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _bars.Dispose();
        }

        base.Dispose(disposing);
    }
}
