using DevExpress.XtraEditors;
using MicBridge.Core.Entities;

namespace MicBridge.UI.Forms;

/// <summary>Bir favorinin ses seviyesi, ducking ve döngü ayarlarını düzenler; kısayolu sabittir (Ctrl+Alt+N).</summary>
public class SlotSettingsDialog : XtraForm
{
    private readonly Controls.StudioSlider _volume = new();
    private readonly LabelControl _volumeValue = new();
    private readonly CheckEdit _ducking = new();
    private readonly CheckEdit _loop = new();

    public float Volume => _volume.Value / 100f;
    public bool TriggersDucking => _ducking.Checked;
    public bool Loop => _loop.Checked;

    public SlotSettingsDialog(SoundboardSlot slot)
    {
        Text = $"Favori {slot.SlotNumber} — Ayarlar";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 190);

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

        var ok = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK, Location = new Point(208, 144), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(299, 144), Width = 85 };
        AcceptButton = ok;
        CancelButton = cancel;

        Controls.AddRange(new Control[] { volumeLabel, _volume, _volumeValue, _ducking, _loop, ok, cancel });
    }
}
