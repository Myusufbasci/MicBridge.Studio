using DevExpress.XtraEditors;
using MicBridge.Business.Services;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;

namespace MicBridge.UI.Forms;

/// <summary>
/// Doğal dil isteğinden Gemini ile ses efekti (preset) üretir; parametreleri önizletir, uygulatır veya kaydettirir.
/// </summary>
public class AiPresetPromptDialog : BaseStudioForm
{
    /// <summary>Önizleme satırı: değer çubuğu (salt okunur) ve sayısal gösterge; çubuk 0,1 hassasiyetle çalışır.</summary>
    private sealed class ParameterRow
    {
        private const int Scale = 10;
        private readonly TrackBarControl _track = new();
        private readonly SpinEdit _spin = new();

        public ParameterRow(GroupControl parent, string caption, int top, double min, double max)
        {
            _track.Location = new Point(150, top - 4);
            _track.Size = new Size(330, 30);
            _track.Properties.Minimum = (int)(min * Scale);
            _track.Properties.Maximum = (int)(max * Scale);
            _track.Properties.TickStyle = TickStyle.None;
            _track.Properties.ReadOnly = true;

            _spin.Location = new Point(492, top);
            _spin.Width = 110;
            _spin.Properties.ReadOnly = true;
            _spin.Properties.Increment = 0;
            _spin.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _spin.Properties.DisplayFormat.FormatString = "0.0";

            parent.Controls.AddRange(new Control[] { new LabelControl { Text = caption, Location = new Point(12, top + 3) }, _track, _spin });
        }

        public void Show(double value)
        {
            _spin.Value = (decimal)value;
            _track.Value = (int)Math.Round(value * Scale);
        }
    }

    private readonly AppServices _services;
    private readonly MemoEdit _prompt = new();
    private readonly SimpleButton _generate = new() { Text = "Üret", Location = new Point(16, 146), Width = 100 };
    private readonly SimpleButton _abandon = new() { Text = "Vazgeç", Location = new Point(122, 146), Width = 100, Visible = false };
    private readonly MarqueeProgressBarControl _busy = new() { Location = new Point(232, 150), Size = new Size(412, 20), Visible = false };
    private readonly TextEdit _name = new();
    private readonly MemoEdit _description = new();
    private readonly ParameterRow _pitch, _gate, _low, _mid, _high, _limiter;
    private readonly SimpleButton _apply = new() { Text = "Uygula", Width = 110, Enabled = false };
    private readonly SimpleButton _saveAndApply = new() { Text = "Kaydet ve Uygula", Width = 150, Enabled = false };
    private CancellationTokenSource? _cts;
    private VoicePreset? _preview;

    /// <summary>Motora uygulanan preset; hiçbiri uygulanmadıysa null.</summary>
    public VoicePreset? AppliedPreset { get; private set; }

    /// <summary>Uygulanan preset veritabanına da kaydedildiyse true.</summary>
    public bool Saved { get; private set; }

    public AiPresetPromptDialog(AppServices services)
    {
        _services = services;
        Text = "Akıllı Preset Üret";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(660, 600);

        Controls.Add(new LabelControl { Text = "Nasıl bir ses efekti istiyorsunuz?", Location = new Point(16, 14) });
        if (!services.GeminiOptions.HasUsableKey)
        {
            var hint = new LabelControl { Text = AiUi.MissingKeyHint, Location = new Point(16, 34), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(628, 18) };
            hint.Appearance.ForeColor = Color.Orange;
            Controls.Add(hint);
        }

        _prompt.Location = new Point(16, 56);
        _prompt.Size = new Size(628, 80);
        _prompt.Properties.NullValuePrompt = "Örnek: Beni eski bir askeri telsizden konuşan bir pilot gibi göster.";
        _prompt.Properties.NullValuePromptShowForEmptyValue = true;
        _prompt.Properties.MaxLength = 500;

        var preview = new GroupControl { Text = "Önizleme", Location = new Point(16, 184), Size = new Size(628, 350) };
        _name.Location = new Point(150, 32);
        _name.Width = 452;
        _name.Properties.ReadOnly = true;
        preview.Controls.AddRange(new Control[] { new LabelControl { Text = "Ad", Location = new Point(12, 35) }, _name });
        _pitch = new ParameterRow(preview, "Perde (yarım ton)", 68, -12, 12);
        _gate = new ParameterRow(preview, "Gürültü kapısı (dB)", 100, -90, 0);
        _low = new ParameterRow(preview, "Bas EQ (dB)", 132, -18, 18);
        _mid = new ParameterRow(preview, "Orta EQ (dB)", 164, -18, 18);
        _high = new ParameterRow(preview, "Tiz EQ (dB)", 196, -18, 18);
        _limiter = new ParameterRow(preview, "Limiter (dB)", 228, -30, 0);
        _description.Location = new Point(12, 268);
        _description.Size = new Size(590, 70);
        _description.Properties.ReadOnly = true;
        preview.Controls.Add(_description);

        _apply.Location = new Point(244, 552);
        _saveAndApply.Location = new Point(360, 552);
        var close = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Location = new Point(522, 552), Width = 122 };
        CancelButton = close;

        _generate.Click += async (_, _) => await GenerateAsync();
        _abandon.Click += (_, _) => _cts?.Cancel();
        _apply.Click += async (_, _) => await RunSafeAsync(ApplyAsync);
        _saveAndApply.Click += async (_, _) => await RunSafeAsync(SaveAndApplyAsync);

        Controls.AddRange(new Control[] { _prompt, _generate, _abandon, _busy, preview, _apply, _saveAndApply, close });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cts?.Cancel();
        base.OnFormClosing(e);
    }

    private async Task GenerateAsync()
    {
        var text = _prompt.Text.Trim();
        if (text.Length == 0)
        {
            ShowInfo("Lütfen istediğiniz ses efektini yazın.");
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
                    var suggestion = await _services.Ai.GenerateVoicePresetAsync(text).WithCancellation(cts.Token);
                    _services.RunInBackground(s => s.ActivityLog.LogAsync(ActivityType.AiPrompt, "AI ses efekti istendi.", text));
                    ShowPreview(suggestion);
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
        _generate.Enabled = !busy;
        _abandon.Visible = busy;
        _busy.Visible = busy;
        _prompt.Properties.ReadOnly = busy;
    }

    private void ShowPreview(AiPresetSuggestion suggestion)
    {
        _preview = suggestion.ToVoicePreset();
        _name.Text = _preview.PresetName;
        _description.Text = _preview.Description ?? string.Empty;
        _pitch.Show(_preview.PitchShiftSemitones);
        _gate.Show(_preview.GateThresholdDb);
        _low.Show(_preview.EqLowGainDb);
        _mid.Show(_preview.EqMidGainDb);
        _high.Show(_preview.EqHighGainDb);
        _limiter.Show(_preview.LimiterThresholdDb);
        _apply.Enabled = _saveAndApply.Enabled = true;
    }

    private Task ApplyAsync()
    {
        _services.Engine.ApplyVoicePreset(_preview);
        AppliedPreset = _preview;
        DialogResult = DialogResult.OK;
        return Task.CompletedTask;
    }

    private async Task SaveAndApplyAsync()
    {
        if (_preview == null) return;

        await using (var scope = _services.CreateScope())
        {
            var names = (await scope.Presets.GetAllAsync()).Select(p => p.PresetName);
            _preview.PresetName = PresetNaming.MakeUnique(_preview.PresetName, names);
            await scope.Presets.AddAsync(_preview);
        }

        Saved = true;
        await ApplyAsync();
    }
}
