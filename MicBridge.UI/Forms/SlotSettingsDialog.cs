using DevExpress.XtraEditors;
using MicBridge.Core.Entities;

namespace MicBridge.UI.Forms;

/// <summary>Bir slotun ses seviyesi, ducking, döngü ve kısayol tuşu ayarlarını düzenler.</summary>
public class SlotSettingsDialog : XtraForm
{
    private readonly TrackBarControl _volume = new();
    private readonly LabelControl _volumeValue = new();
    private readonly CheckEdit _ducking = new();
    private readonly CheckEdit _loop = new();
    private readonly TextEdit _hotkey = new();

    public float Volume => _volume.Value / 100f;
    public bool TriggersDucking => _ducking.Checked;
    public bool Loop => _loop.Checked;
    public string? HotkeyChord => string.IsNullOrWhiteSpace(_hotkey.Text) ? null : _hotkey.Text;

    public SlotSettingsDialog(SoundboardSlot slot)
    {
        Text = $"Slot {slot.SlotNumber} — Ayarlar";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 270);

        var volumeLabel = new LabelControl { Text = "Ses seviyesi:", Location = new Point(16, 20) };
        _volume.Properties.Minimum = 0;
        _volume.Properties.Maximum = 100;
        _volume.Properties.TickFrequency = 10;
        _volume.Location = new Point(110, 12);
        _volume.Width = 220;
        _volume.Value = (int)Math.Round(slot.Volume * 100);
        _volumeValue.Location = new Point(340, 20);
        _volume.EditValueChanged += (_, _) => _volumeValue.Text = $"%{_volume.Value}";
        _volumeValue.Text = $"%{_volume.Value}";

        _ducking.Text = "Çalarken mikrofonu kıs (ducking)";
        _ducking.Checked = slot.TriggersDucking;
        _ducking.Location = new Point(14, 76);
        _ducking.Width = 360;

        _loop.Text = "Döngüde çal (loop)";
        _loop.Checked = slot.Loop;
        _loop.Location = new Point(14, 106);
        _loop.Width = 360;

        var hotkeyLabel = new LabelControl { Text = "Kısayol tuşu:", Location = new Point(16, 148) };
        _hotkey.Location = new Point(110, 144);
        _hotkey.Width = 220;
        _hotkey.Text = slot.HotkeyChord ?? string.Empty;
        _hotkey.Properties.NullValuePrompt = "Tuş kombinasyonuna basın";
        _hotkey.KeyDown += CaptureHotkey;
        _hotkey.KeyPress += (_, e) => e.Handled = true;
        var hint = new LabelControl
        {
            Text = "Kutuya tıklayıp tuşa basın (örn. F1, Ctrl+1). Silmek için Delete.",
            Location = new Point(16, 176)
        };
        hint.Appearance.ForeColor = Color.Gray;

        var ok = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK, Location = new Point(208, 224), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(299, 224), Width = 85 };
        // No AcceptButton/CancelButton: Enter and Esc must be capturable as hotkeys.

        Controls.AddRange(new Control[] { volumeLabel, _volume, _volumeValue, _ducking, _loop, hotkeyLabel, _hotkey, hint, ok, cancel });
    }

    private void CaptureHotkey(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        if (e.KeyData is Keys.Delete or Keys.Back)
        {
            _hotkey.Text = string.Empty;
            return;
        }

        var chord = HotkeyFormatter.Format(e.KeyData);
        if (chord != null)
            _hotkey.Text = chord;
    }
}
