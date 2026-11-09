using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>Bir ses parçasının başlık, kategori ve etiketlerini düzenler; kuralları varlık sınıflarından alır.</summary>
public class AudioTrackEditForm : XtraForm
{
    private readonly TextEdit _title = new();
    private readonly LookUpEdit _category = new();
    private readonly TokenEdit _tags = new();
    private readonly DXErrorProvider _errors = new();

    public string TrackTitle => _title.Text.Trim();
    public int CategoryId => _category.EditValue is int id ? id : 0;
    public IReadOnlyList<string> Tags { get; private set; } = Array.Empty<string>();

    public AudioTrackEditForm(AudioTrack track, IEnumerable<Category> categories, IEnumerable<string> knownTags)
    {
        Text = "Ses Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 330);

        _title.Location = new Point(110, 16);
        _title.Width = 392;
        _title.Text = track.Title;

        _category.Location = new Point(110, 52);
        _category.Width = 392;
        _category.Properties.DataSource = categories.OrderBy(c => c.Name).ToList();
        _category.Properties.ValueMember = nameof(Category.Id);
        _category.Properties.DisplayMember = nameof(Category.Name);
        _category.Properties.Columns.Add(new LookUpColumnInfo(nameof(Category.Name), "Kategori"));
        _category.Properties.ShowHeader = false;
        _category.Properties.NullText = "Kategori seçin...";
        _category.EditValue = track.CategoryId;

        // Manual mode lets the user create tags that do not exist yet; known tags are offered as suggestions.
        _tags.Location = new Point(110, 88);
        _tags.Width = 392;
        _tags.Properties.EditMode = TokenEditMode.Manual;
        _tags.Properties.Separators.Clear();
        _tags.Properties.Separators.Add(",");
        _tags.Properties.NullText = "Etiket yazıp Enter'a basın";
        foreach (var name in knownTags.Distinct())
            _tags.Properties.Tokens.AddToken(name, name);
        _tags.EditValue = string.Join(",", track.Tags.Select(t => t.Name));

        Controls.AddRange(new Control[]
        {
            Label("Başlık:", 20), _title,
            Label("Kategori:", 56), _category,
            Label("Etiketler:", 92), _tags,
            Label("Dosya:", 140), Info(track.FilePath, 140),
            Label("Süre:", 170), Info(TimeSpan.FromSeconds(track.DurationSeconds).ToString(@"mm\:ss"), 170),
            Label("Boyut / Format:", 200), Info($"{track.FileSizeKb:N0} KB / {track.Format.ToString().ToUpperInvariant()}", 200)
        });

        var save = new SimpleButton { Text = "Kaydet", Location = new Point(322, 280), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(417, 280), Width = 85 };
        save.Click += (_, _) => TrySave();
        AcceptButton = save;
        CancelButton = cancel;
        Controls.AddRange(new Control[] { save, cancel });
    }

    // Each field is checked by the entity that owns the rule, so the messages match what the service would report.
    private void TrySave()
    {
        _errors.ClearErrors();
        bool valid = true;

        valid &= Check(_title, () => _ = new AudioTrack { Title = _title.Text });
        if (CategoryId == 0)
        {
            _errors.SetError(_category, "Lütfen bir kategori seçin.", ErrorType.Critical);
            valid = false;
        }

        var tags = new List<string>();
        valid &= Check(_tags, () =>
        {
            foreach (var raw in (_tags.EditValue as string ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var name = new Tag { Name = raw }.Name;
                if (!tags.Contains(name)) tags.Add(name);
            }
        });

        if (!valid) return;
        Tags = tags;
        DialogResult = DialogResult.OK;
    }

    private bool Check(BaseEdit editor, Action validate)
    {
        try
        {
            validate();
            return true;
        }
        catch (EntityValidationException ex)
        {
            _errors.SetError(editor, ex.UserMessage, ErrorType.Critical);
            return false;
        }
    }

    private static LabelControl Label(string text, int top) => new() { Text = text, Location = new Point(20, top) };

    private static LabelControl Info(string text, int top)
    {
        var label = new LabelControl
        {
            Text = text,
            Location = new Point(110, top),
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(392, 20)
        };
        label.Appearance.ForeColor = Color.Gray;
        label.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisPath;
        return label;
    }
}
