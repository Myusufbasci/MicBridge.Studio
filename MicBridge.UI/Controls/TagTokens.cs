using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace MicBridge.UI.Controls;

/// <summary>Etiket kutularının (TokenEdit) ortak ayarı: virgül veya Enter ile yeni etiket yazılabilir.</summary>
internal static class TagTokens
{
    public static void Configure(TokenEdit edit, string nullText)
    {
        edit.Properties.EditMode = TokenEditMode.Manual;
        edit.Properties.Separators.Clear();
        edit.Properties.Separators.Add(",");
        edit.Properties.NullText = nullText;
        // Manual mode rejects a typed tag that is not in Tokens unless it is validated here.
        edit.ValidateToken += (_, e) => e.IsValid = !string.IsNullOrWhiteSpace(e.Description);
        // Enter is not a token separator by default; committing the typed text (as on lost focus) makes it one.
        edit.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || edit.IsPopupOpen || !edit.IsTextEditorActive) return;
            edit.CloseTextEditor(true);
            edit.ActivateTextEditor();
            e.Handled = e.SuppressKeyPress = true;
        };
    }
}
