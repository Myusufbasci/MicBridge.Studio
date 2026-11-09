using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>Kategori adı ve açıklamasını alır; ad kuralını <see cref="Category"/> sınıfından doğrular.</summary>
public class CategoryEditDialog : XtraForm
{
    private readonly TextEdit _name = new();
    private readonly MemoEdit _description = new();
    private readonly DXErrorProvider _errors = new();

    public string CategoryName => _name.Text.Trim();
    public string? Description => string.IsNullOrWhiteSpace(_description.Text) ? null : _description.Text.Trim();

    public CategoryEditDialog(string title, string name, string? description)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 220);

        _name.Location = new Point(90, 16);
        _name.Width = 314;
        _name.Text = name;

        _description.Location = new Point(90, 52);
        _description.Size = new Size(314, 100);
        _description.Text = description ?? string.Empty;

        var save = new SimpleButton { Text = "Kaydet", Location = new Point(230, 176), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(321, 176), Width = 85 };
        save.Click += (_, _) => TrySave();
        AcceptButton = save;
        CancelButton = cancel;

        Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Ad:", Location = new Point(16, 20) }, _name,
            new LabelControl { Text = "Açıklama:", Location = new Point(16, 56) }, _description,
            save, cancel
        });
    }

    private void TrySave()
    {
        _errors.ClearErrors();
        try
        {
            _ = new Category { Name = _name.Text };
            DialogResult = DialogResult.OK;
        }
        catch (EntityValidationException ex)
        {
            _errors.SetError(_name, ex.UserMessage, ErrorType.Critical);
        }
    }
}
