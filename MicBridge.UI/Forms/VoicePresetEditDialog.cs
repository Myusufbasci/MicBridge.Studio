using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>Ses efektinin adını, açıklamasını ve tüm parametrelerini (varlıktaki aralıklarla sınırlı) düzenler.</summary>
public class VoicePresetEditDialog : XtraForm
{
    /// <summary>Çubuk ve sayı kutusu birbirini güncelleyen tek bir parametre satırı; 0,1 hassasiyetle çalışır.</summary>
    private sealed class ParameterEditor
    {
        private const int Scale = 10;
        private readonly TrackBarControl _track = new();
        private readonly SpinEdit _spin = new();

        public ParameterEditor(Control parent, string caption, int top, double min, double max, double value)
        {
            _track.Location = new Point(150, top - 4);
            _track.Size = new Size(260, 30);
            _track.Properties.Minimum = (int)(min * Scale);
            _track.Properties.Maximum = (int)(max * Scale);
            _track.Properties.TickStyle = TickStyle.None;

            _spin.Location = new Point(420, top);
            _spin.Width = 90;
            _spin.Properties.MinValue = (decimal)min;
            _spin.Properties.MaxValue = (decimal)max;
            _spin.Properties.Increment = 0.1m;
            _spin.Properties.IsFloatValue = true;
            _spin.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _spin.Properties.DisplayFormat.FormatString = "0.0";

            Value = value;
            // Each editor writes into the other only when the numbers really differ, so the two cannot loop.
            _track.ValueChanged += (_, _) => { if (_spin.Value != (decimal)_track.Value / Scale) _spin.Value = (decimal)_track.Value / Scale; };
            _spin.EditValueChanged += (_, _) => { int t = (int)Math.Round(_spin.Value * Scale); if (_track.Value != t) _track.Value = t; };

            parent.Controls.AddRange(new Control[] { new LabelControl { Text = caption, Location = new Point(16, top + 3) }, _track, _spin });
        }

        public double Value
        {
            get => (double)_spin.Value;
            private set
            {
                _spin.Value = (decimal)value;
                _track.Value = (int)Math.Round(value * Scale);
            }
        }
    }

    private readonly TextEdit _name = new();
    private readonly MemoEdit _description = new();
    private readonly DXErrorProvider _errors = new();
    private readonly ParameterEditor _pitch, _gate, _low, _mid, _high, _limiter;

    /// <param name="source">Düzenlenecek ses efekti; null ise varsayılan değerlerle yeni bir efekt başlatılır.</param>
    public VoicePresetEditDialog(VoicePreset? source)
    {
        var start = source ?? new VoicePreset();
        Text = source == null ? "Yeni Ses Efekti" : "Ses Efekti Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(530, 440);

        _name.Location = new Point(150, 14);
        _name.Width = 360;
        _name.Text = source == null ? string.Empty : start.PresetName;
        _name.Properties.MaxLength = 50;

        _description.Location = new Point(150, 46);
        _description.Size = new Size(360, 60);
        _description.Text = start.Description ?? string.Empty;

        Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Ad:", Location = new Point(16, 18) }, _name,
            new LabelControl { Text = "Açıklama:", Location = new Point(16, 50) }, _description
        });

        _pitch = new ParameterEditor(this, "Perde (yarım ton)", 124, -12, 12, start.PitchShiftSemitones);
        _gate = new ParameterEditor(this, "Gürültü kapısı (dB)", 164, -90, 0, start.GateThresholdDb);
        _low = new ParameterEditor(this, "Bas EQ (dB)", 204, -18, 18, start.EqLowGainDb);
        _mid = new ParameterEditor(this, "Orta EQ (dB)", 244, -18, 18, start.EqMidGainDb);
        _high = new ParameterEditor(this, "Tiz EQ (dB)", 284, -18, 18, start.EqHighGainDb);
        _limiter = new ParameterEditor(this, "Limiter (dB)", 324, -30, 0, start.LimiterThresholdDb);

        var save = new SimpleButton { Text = "Kaydet", Location = new Point(336, 388), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(427, 388), Width = 85 };
        save.Click += (_, _) => TrySave();
        AcceptButton = save;
        CancelButton = cancel;
        Controls.AddRange(new Control[] { save, cancel });
    }

    /// <summary>Penceredeki değerleri hedef varlığa yazar; aralık ve ad kuralları varlığın kendi özelliklerinde denetlenir.</summary>
    public void ApplyTo(VoicePreset target)
    {
        target.PresetName = _name.Text;
        target.Description = string.IsNullOrWhiteSpace(_description.Text) ? null : _description.Text.Trim();
        target.PitchShiftSemitones = _pitch.Value;
        target.GateThresholdDb = _gate.Value;
        target.EqLowGainDb = _low.Value;
        target.EqMidGainDb = _mid.Value;
        target.EqHighGainDb = _high.Value;
        target.LimiterThresholdDb = _limiter.Value;
    }

    private void TrySave()
    {
        _errors.ClearErrors();
        try
        {
            ApplyTo(new VoicePreset());
            DialogResult = DialogResult.OK;
        }
        catch (EntityValidationException ex)
        {
            _errors.SetError(_name, ex.UserMessage, ErrorType.Critical);
        }
    }
}
