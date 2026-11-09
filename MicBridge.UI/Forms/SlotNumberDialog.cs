using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace MicBridge.UI.Forms;

/// <summary>Seçili sesin atanacağı soundboard slotunu (1-32) seçtirir; dolu slotlar içeriğiyle listelenir.</summary>
public class SlotNumberDialog : XtraForm
{
    private readonly ComboBoxEdit _slots = new();

    /// <summary>Seçilen slot numarası (1-32).</summary>
    public int SlotNumber => Math.Max(_slots.SelectedIndex, 0) + 1;

    /// <param name="describeSlot">Slot doluysa içindeki sesin başlığını, boşsa null döndürür.</param>
    public SlotNumberDialog(string trackTitle, Func<int, string?> describeSlot)
    {
        Text = "Slota Ata";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 140);

        int firstFree = 0;
        for (int n = 1; n <= 32; n++)
        {
            var current = describeSlot(n);
            _slots.Properties.Items.Add(current == null ? $"Slot {n} — boş" : $"Slot {n} — {current}");
            if (current == null && firstFree == 0) firstFree = n;
        }

        _slots.Location = new Point(16, 44);
        _slots.Width = 408;
        _slots.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _slots.SelectedIndex = Math.Max(firstFree, 1) - 1;

        var ok = new SimpleButton { Text = "Ata", DialogResult = DialogResult.OK, Location = new Point(248, 92), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(339, 92), Width = 85 };
        AcceptButton = ok;
        CancelButton = cancel;

        var label = new LabelControl
        {
            Text = $"'{trackTitle}' için slot seçin:",
            Location = new Point(16, 16),
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(408, 20)
        };
        label.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        Controls.AddRange(new Control[] { label, _slots, ok, cancel });
    }
}
