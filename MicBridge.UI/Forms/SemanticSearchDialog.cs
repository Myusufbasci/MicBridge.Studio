using DevExpress.XtraEditors;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;

namespace MicBridge.UI.Forms;

/// <summary>
/// Doğal dille ses arar: kütüphaneyi Gemini'ye gönderir, seçilen sesi gerekçesiyle gösterir; hemen çalar veya slota atatır.
/// </summary>
public class SemanticSearchDialog : BaseStudioForm
{
    private readonly AppServices _services;
    private readonly IReadOnlyList<AudioTrack> _library;
    private readonly IReadOnlyList<SoundboardSlot> _slots;
    private readonly TextEdit _query = new();
    private readonly SimpleButton _search = new() { Text = "Ara", Location = new Point(444, 36), Width = 100 };
    private readonly SimpleButton _abandon = new() { Text = "Vazgeç", Location = new Point(550, 36), Width = 90, Visible = false };
    private readonly MarqueeProgressBarControl _busy = new() { Location = new Point(16, 82), Size = new Size(624, 18), Visible = false };
    private readonly LabelControl _match = new() { Location = new Point(16, 108), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(624, 24) };
    private readonly LabelControl _details = new() { Location = new Point(16, 134), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(624, 20) };
    private readonly MemoEdit _reason = new() { Location = new Point(16, 160), Size = new Size(624, 70) };
    private readonly SimpleButton _play = new() { Text = "Çal", Width = 90, Enabled = false };
    private readonly SimpleButton _stop = new() { Text = "Durdur", Width = 90, Enabled = false };
    private readonly SimpleButton _assign = new() { Text = "Slota Ata", Width = 110, Enabled = false };
    private CancellationTokenSource? _cts;
    private AudioTrack? _found;

    /// <summary>"Slota Ata" ile kapatıldığında atanacak ses; aksi halde null.</summary>
    public AudioTrack? TrackToAssign { get; private set; }

    /// <param name="library">Kategori ve etiketleriyle yüklenmiş tüm ses parçaları.</param>
    /// <param name="slots">Soundboard'un güncel slotları; bulunan ses bir slottaysa o slot çalınır.</param>
    public SemanticSearchDialog(AppServices services, IReadOnlyList<AudioTrack> library, IReadOnlyList<SoundboardSlot> slots)
    {
        _services = services;
        _library = library;
        _slots = slots;
        Text = "Doğal Dil ile Ses Bul";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(656, 320);

        Controls.Add(new LabelControl { Text = "Aradığınız sesi tarif edin:", Location = new Point(16, 14) });
        _query.Location = new Point(16, 38);
        _query.Width = 420;
        _query.Properties.NullValuePrompt = "Örnek: Yarış kazandığımda arkada çalacak coşkulu bir şey";
        _query.Properties.NullValuePromptShowForEmptyValue = true;
        _query.Properties.MaxLength = 300;
        AcceptButton = _search;

        if (!services.GeminiOptions.HasUsableKey)
        {
            var hint = new LabelControl { Text = AiUi.MissingKeyHint, Location = new Point(16, 62), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(624, 18) };
            hint.Appearance.ForeColor = Color.Orange;
            Controls.Add(hint);
        }

        _match.Appearance.Font = new Font("Segoe UI Semibold", 11f);
        _details.Appearance.ForeColor = Color.Gray;
        _reason.Properties.ReadOnly = true;

        _play.Location = new Point(16, 270);
        _stop.Location = new Point(112, 270);
        _assign.Location = new Point(208, 270);
        var close = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Location = new Point(550, 270), Width = 90 };
        CancelButton = close;

        _search.Click += async (_, _) => await SearchAsync();
        _abandon.Click += (_, _) => _cts?.Cancel();
        _play.Click += async (_, _) => await RunSafeAsync(PlayAsync);
        _stop.Click += (_, _) => StopPlayback();
        _assign.Click += (_, _) =>
        {
            StopPlayback();
            TrackToAssign = _found;
            DialogResult = DialogResult.Yes;
        };

        Controls.AddRange(new Control[] { _query, _search, _abandon, _busy, _match, _details, _reason, _play, _stop, _assign, close });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cts?.Cancel();
        // A preview must not keep sounding after the window that started it is gone.
        _services.Engine.StopPreview();
        base.OnFormClosing(e);
    }

    private async Task SearchAsync()
    {
        var text = _query.Text.Trim();
        if (text.Length == 0)
        {
            ShowInfo("Lütfen aramak istediğiniz sesi tarif edin.");
            return;
        }
        if (_library.Count == 0)
        {
            ShowInfo("Kütüphanede henüz ses yok. Önce Kütüphane sekmesinden ses ekleyin.");
            return;
        }

        var cts = _cts = new CancellationTokenSource();
        SetBusy(true);
        try
        {
            await RunSafeAsync(async () =>
            {
                try
                {
                    var items = _library.Select(AudioTrackSearchItem.From).ToList();
                    var result = await _services.Ai.SearchSoundSemanticAsync(text, items).WithCancellation(cts.Token);
                    _services.RunInBackground(s => s.ActivityLog.LogAsync(ActivityType.AiPrompt, "AI ile ses arandı.", text));
                    ShowResult(result);
                }
                catch (OperationCanceledException)
                {
                    // The user gave up waiting; nothing to report.
                }
            });
        }
        finally
        {
            if (!IsDisposed) SetBusy(false);
            cts.Dispose();
            _cts = null;
        }
    }

    private void SetBusy(bool busy)
    {
        _search.Enabled = !busy;
        _abandon.Visible = busy;
        _busy.Visible = busy;
    }

    private void ShowResult(AiSearchResult result)
    {
        _found = result.AudioTrackId is int id ? _library.FirstOrDefault(t => t.Id == id) : null;
        _reason.Text = result.Reason;
        _play.Enabled = _stop.Enabled = _assign.Enabled = _found != null;

        if (_found == null)
        {
            _match.Text = "Uygun bir ses bulunamadı.";
            _details.Text = string.Empty;
            return;
        }

        var slot = SlotOf(_found);
        _match.Text = _found.Title;
        _details.Text = $"{_found.Category?.Name ?? "-"}  |  {string.Join(" ", _found.Tags.Select(t => "#" + t.Name))}  |  " +
                        (slot == null ? "Slotta değil" : $"Slot {slot.SlotNumber}");
    }

    private SoundboardSlot? SlotOf(AudioTrack track) => _slots.FirstOrDefault(s => s.AudioTrackId == track.Id);

    private async Task PlayAsync()
    {
        if (_found == null) return;
        var track = _found;

        if (SlotOf(track) is { } slot)
            _services.Engine.PlaySlot(slot.SlotNumber);
        else
            // Decoding a whole file is too slow for the UI thread.
            await Task.Run(() => _services.Engine.PlayPreview(track));

        _services.RunInBackground(s => s.Tracks.RecordPlayAsync(track.Id, "AI arama"));
    }

    private void StopPlayback()
    {
        _services.Engine.StopPreview();
        if (_found != null && SlotOf(_found) is { } slot)
            _services.Engine.StopSlot(slot.SlotNumber);
    }
}
