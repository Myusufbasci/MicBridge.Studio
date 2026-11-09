using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using MicBridge.Core.Dtos;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>AI'nin önerdiği kategori ve etiketleri gösterir; kullanıcı etiketleri düzenleyip kabul eder.</summary>
public class TagSuggestionDialog : XtraForm
{
    private readonly CheckEdit _changeCategory = new() { Location = new Point(16, 56), Width = 468 };
    private readonly TokenEdit _tags = new() { Location = new Point(16, 120), Width = 468 };
    private readonly DXErrorProvider _errors = new();

    /// <summary>Kullanıcı önerilen kategoriye geçmeyi onayladı mı.</summary>
    public bool ChangeCategory => _changeCategory.Enabled && _changeCategory.Checked;

    /// <summary>Mevcut etiketlere eklenecek (normalize edilmiş, benzersiz) etiketler.</summary>
    public IReadOnlyList<string> Tags { get; private set; } = Array.Empty<string>();

    public TagSuggestionDialog(string trackTitle, string? currentCategory, AiTagSuggestion suggestion)
    {
        Text = "Etiket Önerisi";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(500, 220);

        var title = new LabelControl { Text = $"Ses: {trackTitle}", Location = new Point(16, 16), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(468, 20) };
        title.Appearance.Font = new Font("Segoe UI Semibold", 10f);
        title.Appearance.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;

        bool differs = suggestion.CategoryName != null
            && !string.Equals(suggestion.CategoryName, currentCategory, StringComparison.OrdinalIgnoreCase);
        _changeCategory.Enabled = differs;
        _changeCategory.Text = suggestion.CategoryName == null
            ? "Kategori önerisi yok"
            : differs
                ? $"Kategoriyi '{suggestion.CategoryName}' olarak değiştir (şu an: {currentCategory ?? "-"})"
                : $"Önerilen kategori mevcut kategoriyle aynı: {suggestion.CategoryName}";
        _changeCategory.Checked = differs;

        // Manual mode lets the user fix or add tags before accepting.
        _tags.Properties.EditMode = TokenEditMode.Manual;
        _tags.Properties.Separators.Clear();
        _tags.Properties.Separators.Add(",");
        _tags.Properties.NullText = "Etiket yazıp Enter'a basın";
        // The edit value can only map to tokens that exist, so the suggestions are registered first.
        foreach (var tag in suggestion.Tags)
            _tags.Properties.Tokens.AddToken(tag, tag);
        _tags.EditValue = string.Join(",", suggestion.Tags);

        var accept = new SimpleButton { Text = "Uygula", Location = new Point(306, 176), Width = 85 };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Location = new Point(399, 176), Width = 85 };
        accept.Click += (_, _) => TryAccept();
        AcceptButton = accept;
        CancelButton = cancel;

        Controls.AddRange(new Control[]
        {
            title, _changeCategory,
            new LabelControl { Text = "Önerilen etiketler (mevcut etiketlere eklenir):", Location = new Point(16, 96) },
            _tags, accept, cancel
        });
    }

    private void TryAccept()
    {
        _errors.ClearErrors();
        var tags = new List<string>();
        try
        {
            foreach (var raw in (_tags.EditValue as string ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var name = new Tag { Name = raw }.Name;
                if (!tags.Contains(name)) tags.Add(name);
            }
        }
        catch (EntityValidationException ex)
        {
            _errors.SetError(_tags, ex.UserMessage, ErrorType.Critical);
            return;
        }

        Tags = tags;
        DialogResult = DialogResult.OK;
    }
}
