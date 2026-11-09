using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Core.Entities;

namespace MicBridge.UI.Forms;

/// <summary>İçe aktarılacak seslerin ekleneceği kategoriyi seçtirir.</summary>
public class CategoryPickerDialog : XtraForm
{
    private readonly LookUpEdit _lookup = new();

    /// <summary>Seçilen kategorinin kimliği; seçim yapılmadıysa null.</summary>
    public int? SelectedCategoryId => _lookup.EditValue is int id ? id : null;

    public CategoryPickerDialog(string title, IEnumerable<Category> categories)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 130);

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

        var ok = new SimpleButton { Text = "Tamam", DialogResult = DialogResult.OK, Location = new Point(208, 84), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(299, 84), Width = 85 };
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

        Controls.AddRange(new Control[] { new LabelControl { Text = "Eklenecek kategori:", Location = new Point(16, 16) }, _lookup, ok, cancel });
    }
}
