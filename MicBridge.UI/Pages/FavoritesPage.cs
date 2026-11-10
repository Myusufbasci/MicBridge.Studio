using DevExpress.XtraEditors;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Controls;
using MicBridge.UI.Forms;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>
/// "Favoriler" sayfası: telefon uygulamasındaki üç tuşun karşılığı olan favorilerin atanması,
/// ayarları (ses seviyesi, ducking, döngü), çalınması ve boşaltılması.
/// </summary>
public sealed class FavoritesPage : StudioPage
{
    private readonly FavoriteCard[] _cards = new FavoriteCard[SoundboardSlot.MaxSlotNumber];
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 250 };

    public FavoritesPage(StudioController controller) : base(controller, "Favoriler")
    {
        for (int i = 0; i < _cards.Length; i++)
        {
            int number = i + 1;
            var card = new FavoriteCard(number);
            card.Play.Click += (_, _) => Toggle(number);
            card.Assign.Click += async (_, _) => await AssignAsync(number);
            card.Settings.Click += async (_, _) => await EditSettingsAsync(number);
            card.Clear.Click += async (_, _) => await RunSafeAsync(() => Controller.ClearFavoriteAsync(number));
            _cards[i] = card;
            Controls.Add(card);
        }

        controller.FavoritesChanged += (_, _) => Bind();
        _timer.Tick += (_, _) => RefreshPlaying();
        VisibleChanged += (_, _) => _timer.Enabled = Visible;
    }

    public override void OnActivated() => Bind();

    protected override void LayoutPage()
    {
        if (_cards[^1] == null) return;
        const int gap = 16;
        int width = (Width - PadLeft - PadRight - gap * (_cards.Length - 1)) / _cards.Length;
        for (int i = 0; i < _cards.Length; i++)
            _cards[i].Bounds = new Rectangle(PadLeft + i * (width + gap), ContentTop, width, 236);
    }

    private void Bind()
    {
        Subtitle = $"{Controller.AssignedFavoriteCount} / {SoundboardSlot.MaxSlotNumber} dolu";
        foreach (var card in _cards)
            card.Bind(Controller.GetFavorite(card.SlotNumber), Controller.IsFavoriteMissing(card.SlotNumber));
        RefreshPlaying();
    }

    private void RefreshPlaying()
    {
        foreach (var card in _cards)
            card.SetPlaying(Controller.Engine.IsSlotPlaying(card.SlotNumber));
    }

    private void Toggle(int number)
    {
        try
        {
            if (!Controller.ToggleFavorite(number)) _ = AssignAsync(number);
        }
        catch (MicBridgeException ex)
        {
            Host.ShowWarning(ex.UserMessage);
        }

        RefreshPlaying();
    }

    private Task AssignAsync(int number) => RunSafeAsync(async () =>
    {
        if (Controller.Tracks.Count == 0)
        {
            Host.ShowInfo("Kütüphanede henüz ses yok. Önce Kütüphane sayfasından ses ekleyin.");
            return;
        }

        var current = Controller.GetFavorite(number)?.AudioTrackId;
        using var dialog = new TrackPickerDialog(number, Controller.Tracks, current);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedTrackId is not int trackId || trackId == current) return;
        await Controller.AssignFavoriteAsync(number, trackId);
    });

    private Task EditSettingsAsync(int number) => RunSafeAsync(async () =>
    {
        if (Controller.GetFavorite(number) is not { } slot) return;
        using var dialog = new SlotSettingsDialog(slot);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await Controller.SaveFavoriteSettingsAsync(number, dialog.Volume, dialog.TriggersDucking, dialog.Loop);
    });

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>Tek favorinin kartı: kısayol, ses, ayar özeti ve işlem düğmeleri.</summary>
    private sealed class FavoriteCard : XtraUserControl
    {
        private SoundboardSlot? _slot;
        private bool _missing;
        private bool _playing;

        public FavoriteCard(int slotNumber)
        {
            SlotNumber = slotNumber;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = StudioTheme.Surface;
            Controls.AddRange(new Control[] { Play, Assign, Settings, Clear });
        }

        public int SlotNumber { get; }
        public StudioButton Play { get; } = new() { Text = "Çal", IconName = "play" };
        public StudioButton Assign { get; } = new() { Text = "Ses Ata" };
        public StudioButton Settings { get; } = new() { Kind = StudioButtonKind.Ghost, IconName = "gear", ToolTip = "Ayarlar", Width = 32 };
        public StudioButton Clear { get; } = new() { Kind = StudioButtonKind.DangerGhost, IconName = "x", ToolTip = "Favoriyi boşalt", Width = 32 };

        public void Bind(SoundboardSlot? slot, bool missing)
        {
            _slot = slot;
            _missing = missing;
            bool assigned = slot?.IsAssigned == true;
            Play.Visible = Settings.Visible = Clear.Visible = assigned;
            Assign.Text = assigned ? "Değiştir" : "Ses Ata";
            Assign.Kind = assigned ? StudioButtonKind.Secondary : StudioButtonKind.Accent;
            PerformLayout();
            Invalidate();
        }

        public void SetPlaying(bool playing)
        {
            if (playing == _playing) return;
            _playing = playing;
            BackColor = playing ? StudioTheme.AccentSoft : StudioTheme.Surface;
            Play.Text = playing ? "Durdur" : "Çal";
            Play.IconName = playing ? "stop" : "play";
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int y = Height - 16 - 32;
            Play.Bounds = new Rectangle(16, y, 84, 32);
            // Not Play.Visible: it reads false whenever the page itself is hidden.
            Assign.Bounds = _slot?.IsAssigned == true ? new Rectangle(108, y, 84, 32) : new Rectangle(16, y, Width - 32, 32);
            Clear.Bounds = new Rectangle(Width - 16 - 32, y, 32, 32);
            Settings.Bounds = new Rectangle(Clear.Left - 4 - 32, y, 32, 32);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(StudioTheme.Background);
            bool assigned = _slot?.IsAssigned == true;
            var border = _playing ? StudioTheme.Accent : _missing ? StudioTheme.Blend(StudioTheme.Amber, StudioTheme.Surface, 0.45f) : StudioTheme.Border;
            StudioTheme.FillBox(g, ClientRectangle, _playing ? StudioTheme.AccentSoft : StudioTheme.Surface, border, StudioTheme.Radius, dashed: !assigned);

            DrawSectionLabel(g, $"Favori {SlotNumber}", 16, 16);
            var hotkey = SoundboardSlot.DefaultHotkeyFor(SlotNumber);
            StudioTheme.DrawText(g, hotkey, StudioTheme.Mono(11), _playing ? StudioTheme.AccentText : StudioTheme.TextMuted,
                new Rectangle(16, 12, Width - 32, 18), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            if (!assigned)
            {
                StudioTheme.DrawText(g, "Boş", StudioTheme.Sans(15, semibold: true), StudioTheme.TextSecondary, new Rectangle(16, 40, Width - 32, 24));
                return;
            }

            var track = _slot!.AudioTrack;
            StudioTheme.DrawText(g, track?.Title ?? $"Ses #{_slot.AudioTrackId}", StudioTheme.Sans(15, semibold: true), StudioTheme.Text, new Rectangle(16, 40, Width - 32, 24));
            var meta = _missing ? "Dosya bulunamadı" : track == null ? string.Empty : $"{StudioTheme.FormatDuration(track.DurationSeconds)} · {StudioTheme.FormatSize(track.FileSizeKb)}";
            StudioTheme.DrawText(g, meta, StudioTheme.Mono(12), _missing ? StudioTheme.Amber : StudioTheme.TextSecondary, new Rectangle(16, 66, Width - 32, 18));

            var rows = new[]
            {
                ("Ses seviyesi", $"%{_slot.Volume * 100:0}"),
                ("Ducking", _slot.TriggersDucking ? "Açık" : "Kapalı"),
                ("Döngü", _slot.Loop ? "Açık" : "Kapalı")
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 104 + i * 22;
                StudioTheme.DrawText(g, rows[i].Item1, StudioTheme.Sans(12), StudioTheme.TextMuted, new Rectangle(16, y, 120, 18));
                StudioTheme.DrawText(g, rows[i].Item2, StudioTheme.Mono(12), StudioTheme.TextSecondary, new Rectangle(16, y, Width - 32, 18), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
