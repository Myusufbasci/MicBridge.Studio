using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Core.Entities;

namespace MicBridge.UI.Forms;

/// <summary>İçe aktarılacak seslerin ekleneceği kategoriyi seçtirir.</summary>
public class CategoryPickerDialog : XtraForm
{
    private readonly LookUpEdit _lookup = new();
    private readonly CheckEdit _aiTagging = new() { Location = new Point(16, 76), Width = 368 };
    private readonly bool _aiAvailable;

    /// <summary>Seçilen kategorinin kimliği; seçim yapılmadıysa null.</summary>
    public int? SelectedCategoryId => _lookup.EditValue is int id ? id : null;

    /// <summary>"AI ile etiketle" seçeneği işaretliyse true.</summary>
    // Not _aiTagging.Visible: a child of a closed dialog always reports Visible = false.
    public bool UseAiTagging => _aiAvailable && _aiTagging.Checked;

    /// <param name="aiTaggingAvailable">null ise "AI ile etiketle" seçeneği gösterilmez; false ise gösterilir ama kapalıdır (API anahtarı yok).</param>
    public CategoryPickerDialog(string title, IEnumerable<Category> categories, bool? aiTaggingAvailable = null)
    {
        int extra = aiTaggingAvailable == null ? 0 : 32;
        _aiAvailable = aiTaggingAvailable == true;
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 130 + extra);

        var sorted = categories.OrderBy(c => c.Name).ToList();
        _lookup.Location = new Point(16, 40);
        _lookup.Width = 368;
        _lookup.Properties.DataSource = sorted;
        _lookup.Properties.ValueMember = nameof(Category.Id);
        _lookup.Properties.DisplayMember = nameof(Category.Name);
        _lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(Category.Name), "Kategori"));
        _lookup.Properties.ShowHeader = false;
        _lookup.Properties.NullText = "Kategori seçin...";
        _lookup.EditValue = sorted.FirstOrDefault()?.Id;

        var ok = new SimpleButton { Text = "Tamam", DialogResult = DialogResult.OK, Location = new Point(208, 84 + extra), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(299, 84 + extra), Width = 85 };
        ok.Click += (_, _) =>
        {
            if (SelectedCategoryId == null)
            {
                XtraMessageBox.Show(this, "Lütfen bir kategori seçin.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };
        AcceptButton = ok;
        CancelButton = cancel;

        _aiTagging.Visible = aiTaggingAvailable != null;
        _aiTagging.Enabled = aiTaggingAvailable == true;
        _aiTagging.Checked = aiTaggingAvailable == true;
        _aiTagging.Text = aiTaggingAvailable == false ? "AI ile etiketle (Gemini API anahtarı gerekli)" : "AI ile etiketle";
        Controls.Add(_aiTagging);

        Controls.AddRange(new Control[] { new LabelControl { Text = "Eklenecek kategori:", Location = new Point(16, 16) }, _lookup, ok, cancel });
    }
}
