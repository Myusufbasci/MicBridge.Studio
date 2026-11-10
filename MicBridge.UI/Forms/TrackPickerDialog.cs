using DevExpress.XtraEditors;
using MicBridge.Core.Entities;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Forms;

/// <summary>Kütüphaneden aranabilir listeyle (SearchLookUpEdit) favoriye atanacak sesi seçtirir.</summary>
public class TrackPickerDialog : XtraForm
{
    private readonly SearchLookUpEdit _lookup = new();

    private sealed record TrackRow(int Id, string Başlık, string Kategori, string Süre);

    /// <summary>Seçilen ses parçasının kimliği; seçim yapılmadıysa null.</summary>
    public int? SelectedTrackId => _lookup.EditValue is int id ? id : null;

    public TrackPickerDialog(int slotNumber, IEnumerable<AudioTrack> tracks, int? currentTrackId, string okText = "Ata")
    {
        Text = $"Favori {slotNumber} — Ses Ata";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 130);

        var label = new LabelControl { Text = "Ses parçası (aramak için yazın):", Location = new Point(16, 16) };

        _lookup.Location = new Point(16, 40);
        _lookup.Width = 428;
        _lookup.Properties.DataSource = tracks
            .OrderBy(t => t.Title)
            .Select(t => new TrackRow(t.Id, t.Title, t.Category?.Name ?? "-", StudioTheme.FormatDuration(t.DurationSeconds)))
            .ToList();
        _lookup.Properties.ValueMember = nameof(TrackRow.Id);
        _lookup.Properties.DisplayMember = nameof(TrackRow.Başlık);
        _lookup.Properties.NullText = "Ses seçin...";
        _lookup.Properties.PopupView.OptionsBehavior.AutoPopulateColumns = true;
        _lookup.Properties.PopupFormSize = new Size(428, 300);
        _lookup.EditValue = currentTrackId;
        // The id column is needed as the value but means nothing to the user.
        _lookup.Properties.PopupView.DataSourceChanged += (_, _) => HideIdColumn();
        _lookup.Popup += (_, _) => HideIdColumn();

        var ok = new SimpleButton { Text = okText, DialogResult = DialogResult.OK, Location = new Point(268, 84), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(359, 84), Width = 85 };
        ok.Click += (_, _) =>
        {
            if (SelectedTrackId == null)
            {
                XtraMessageBox.Show(this, "Lütfen bir ses parçası seçin.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };
        AcceptButton = ok;
        CancelButton = cancel;

        Controls.AddRange(new Control[] { label, _lookup, ok, cancel });
    }

    private void HideIdColumn()
    {
        var column = _lookup.Properties.PopupView.Columns[nameof(TrackRow.Id)];
        if (column != null) column.Visible = false;
    }
}
