using DevExpress.XtraEditors;
using MicBridge.Business.Services;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.UI.Controls;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>
/// Doğal dil isteğinden Gemini ile ses efekti (preset) üretir; parametreleri önizletir, uygulatır veya kaydettirir.
/// </summary>
public class AiPresetPromptDialog : BaseStudioForm
{
    private const int Pad = 16;
    private const int DialogWidth = 560;

    /// <summary>Önizleme satırı: salt okunur değer çubuğu ve sayısal gösterge; çubuk 0,1 hassasiyetle çalışır.</summary>
    private sealed class ParameterRow
    {
        private const int Scale = 10;
        private readonly StudioSlider _track = new() { CanvasColor = StudioTheme.Surface2 };
        private readonly LabelControl _value = new() { AutoSizeMode = LabelAutoSizeMode.None };

        public ParameterRow(Control parent, string caption, int top, double min, double max)
        {
            var label = new LabelControl { Text = caption, AutoSizeMode = LabelAutoSizeMode.None, Bounds = new Rectangle(Pad, top, 150, 28) };
            label.Appearance.ForeColor = StudioTheme.TextSecondary;
            label.Appearance.Font = StudioTheme.Sans(12);
            label.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            _track.Bounds = new Rectangle(Pad + 156, top, 268, 28);
            _track.Properties.Minimum = (int)(min * Scale);
            _track.Properties.Maximum = (int)(max * Scale);
            _track.Properties.ReadOnly = true;
            _track.FillColor = StudioTheme.Accent;

            _value.Bounds = new Rectangle(DialogWidth - 2 * Pad - Pad - 60, top, 60, 28);
            _value.Appearance.Font = StudioTheme.Mono(12);
            _value.Appearance.ForeColor = StudioTheme.TextSecondary;
            _value.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            _value.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            Show(0);

            parent.Controls.AddRange(new Control[] { label, _track, _value });
        }

        public void Show(double value)
        {
            _value.Text = value.ToString("0.0");
            _track.Value = (int)Math.Round(value * Scale);
        }
    }

    private readonly AppServices _services;
    private readonly MemoEdit _prompt = new();
    private readonly StudioButton _generate = new() { Kind = StudioButtonKind.Accent, Text = "Üret", IconName = "spark" };
    private readonly StudioButton _abandon = new() { Text = "Vazgeç", Visible = false };
    private readonly MarqueeProgressBarControl _busy = new() { Visible = false };
    private readonly StudioPanel _preview = new() { FillColor = StudioTheme.Surface2, Radius = StudioTheme.Radius };
    private readonly LabelControl _name = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly LabelControl _description = new() { AutoSizeMode = LabelAutoSizeMode.None };
    private readonly ParameterRow _pitch, _gate, _low, _mid, _high, _limiter;
    private readonly StudioButton _apply = new() { Text = "Uygula", Enabled = false };
    private readonly StudioButton _saveAndApply = new() { Kind = StudioButtonKind.Accent, Text = "Kaydet ve Uygula", Enabled = false };
    private CancellationTokenSource? _cts;
    private VoicePreset? _previewPreset;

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
        BackColor = StudioTheme.Surface;

        int y = Pad;
        Controls.Add(Caption("Nasıl bir ses efekti istiyorsunuz?", y));
        y += 24;

        _prompt.Bounds = new Rectangle(Pad, y, DialogWidth - 2 * Pad, 76);
        _prompt.Properties.NullValuePrompt = "Örnek: Beni eski bir askeri telsizden konuşan bir pilot gibi göster.";
        _prompt.Properties.NullValuePromptShowForEmptyValue = true;
        _prompt.Properties.MaxLength = 500;
        _prompt.Properties.ScrollBars = ScrollBars.None;
        y += 76 + 12;

        if (!services.GeminiOptions.HasUsableKey)
        {
            var hint = new LabelControl
            {
                Text = AiUi.MissingKeyHint,
                AutoSizeMode = LabelAutoSizeMode.None,
                Bounds = new Rectangle(Pad, y, DialogWidth - 2 * Pad, 34)
            };
            hint.Appearance.ForeColor = StudioTheme.Amber;
            hint.Appearance.Font = StudioTheme.Sans(12);
            hint.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            Controls.Add(hint);
            y += 34 + 8;
        }

        _generate.FitWidth().Location = new Point(Pad, y);
        _abandon.FitWidth().Location = new Point(_generate.Right + 8, y);
        _busy.Bounds = new Rectangle(_abandon.Right + 12, y + 13, DialogWidth - Pad - _abandon.Right - 12, 6);
        y += 32 + 16;

        // Preview card: name, the six parameters and the model's explanation.
        _preview.Bounds = new Rectangle(Pad, y, DialogWidth - 2 * Pad, 316);
        var section = new LabelControl { Text = "ÖNİZLEME", Location = new Point(Pad, Pad) };
        section.Appearance.Font = StudioTheme.Sans(11, semibold: true);
        section.Appearance.ForeColor = StudioTheme.TextMuted;
        _preview.Controls.Add(section);
        _name.Bounds = new Rectangle(Pad, 36, _preview.Width - 2 * Pad, 24);
        _name.Appearance.Font = StudioTheme.Sans(15, semibold: true);
        _name.Appearance.ForeColor = StudioTheme.Text;
        _name.Text = "—";
        _preview.Controls.Add(_name);
        _pitch = new ParameterRow(_preview, "Perde (yarım ton)", 68, -12, 12);
        _gate = new ParameterRow(_preview, "Gürültü kapısı (dB)", 98, -90, 0);
        _low = new ParameterRow(_preview, "Bas EQ (dB)", 128, -18, 18);
        _mid = new ParameterRow(_preview, "Orta EQ (dB)", 158, -18, 18);
        _high = new ParameterRow(_preview, "Tiz EQ (dB)", 188, -18, 18);
        _limiter = new ParameterRow(_preview, "Limiter (dB)", 218, -30, 0);
        _description.Bounds = new Rectangle(Pad, 256, _preview.Width - 2 * Pad, 48);
        _description.Appearance.Font = StudioTheme.Sans(12);
        _description.Appearance.ForeColor = StudioTheme.TextMuted;
        _description.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _description.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        _preview.Controls.Add(_description);
        y += _preview.Height + 16;

        var close = new StudioButton { Kind = StudioButtonKind.Ghost, Text = "Kapat", DialogResult = DialogResult.Cancel }.FitWidth();
        _saveAndApply.FitWidth().Location = new Point(DialogWidth - Pad - _saveAndApply.Width, y);
        _apply.FitWidth().Location = new Point(_saveAndApply.Left - 8 - _apply.Width, y);
        close.Location = new Point(_apply.Left - 8 - close.Width, y);
        CancelButton = close;
        ClientSize = new Size(DialogWidth, y + 32 + Pad);

        _generate.Click += async (_, _) => await GenerateAsync();
        _abandon.Click += (_, _) => _cts?.Cancel();
        _apply.Click += async (_, _) => await RunSafeAsync(ApplyAsync);
        _saveAndApply.Click += async (_, _) => await RunSafeAsync(SaveAndApplyAsync);

        Controls.AddRange(new Control[] { _prompt, _generate, _abandon, _busy, _preview, close, _apply, _saveAndApply });
    }

    private static LabelControl Caption(string text, int top)
    {
        var label = new LabelControl { Text = text, Location = new Point(Pad, top) };
        label.Appearance.ForeColor = StudioTheme.TextSecondary;
        label.Appearance.Font = StudioTheme.Sans(13);
        return label;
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
                    var suggestion = await _services.Ai.GenerateVoicePresetAsync(text, cts.Token);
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
        _previewPreset = suggestion.ToVoicePreset();
        _name.Text = _previewPreset.PresetName;
        _description.Text = _previewPreset.Description ?? string.Empty;
        _pitch.Show(_previewPreset.PitchShiftSemitones);
        _gate.Show(_previewPreset.GateThresholdDb);
        _low.Show(_previewPreset.EqLowGainDb);
        _mid.Show(_previewPreset.EqMidGainDb);
        _high.Show(_previewPreset.EqHighGainDb);
        _limiter.Show(_previewPreset.LimiterThresholdDb);
        _apply.Enabled = _saveAndApply.Enabled = true;
    }

    private Task ApplyAsync()
    {
        _services.Engine.ApplyVoicePreset(_previewPreset);
        AppliedPreset = _previewPreset;
        DialogResult = DialogResult.OK;
        return Task.CompletedTask;
    }

    private async Task SaveAndApplyAsync()
    {
        if (_previewPreset == null) return;

        await using (var scope = _services.CreateScope())
        {
            var names = (await scope.Presets.GetAllAsync()).Select(p => p.PresetName);
            _previewPreset.PresetName = PresetNaming.MakeUnique(_previewPreset.PresetName, names);
            await scope.Presets.AddAsync(_previewPreset);
        }

        Saved = true;
        await ApplyAsync();
    }
}
