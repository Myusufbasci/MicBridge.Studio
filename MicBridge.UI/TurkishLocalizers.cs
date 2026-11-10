using DevExpress.Dialogs.Core.Localization;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace MicBridge.UI;

/// <summary>
/// DevExpress'in hazır İngilizce metinlerinden kullanıcının en sık gördüklerini (mesaj kutusu düğmeleri,
/// tablo arama paneli, dosya aç/kaydet pencereleri) Türkçeye çevirir. Diğer metinler varsayılan değerlerinde kalır.
/// </summary>
internal sealed class TurkishEditorsLocalizer : Localizer
{
    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "İptal",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.XtraMessageBoxAbortButtonText => "Durdur",
        StringId.XtraMessageBoxRetryButtonText => "Yeniden Dene",
        StringId.XtraMessageBoxIgnoreButtonText => "Yoksay",
        _ => base.GetLocalizedString(id)
    };
}

internal sealed class TurkishGridLocalizer : GridLocalizer
{
    public override string GetLocalizedString(GridStringId id) => id switch
    {
        GridStringId.FindControlFindButton => "Bul",
        GridStringId.FindControlClearButton => "Temizle",
        _ => base.GetLocalizedString(id)
    };
}

internal sealed class TurkishDialogsLocalizer : DialogsLocalizer
{
    public override string GetLocalizedString(DialogsStringId id) => id switch
    {
        DialogsStringId.OkButtonText => "Tamam",
        DialogsStringId.CancelButtonText => "İptal",
        DialogsStringId.OpenFileDialogOkButtonText => "Aç",
        DialogsStringId.SaveFileDialogOkButtonText => "Kaydet",
        DialogsStringId.FileNameLabelText => "Dosya adı:",
        DialogsStringId.NewFolderButtonText => "Yeni Klasör",
        DialogsStringId.NewFolderText => "Yeni Klasör",
        DialogsStringId.DetailsView_NameColumnCaption => "Ad",
        DialogsStringId.DetailsView_DateModifiedColumnCaption => "Değiştirme tarihi",
        DialogsStringId.DetailsView_TypeColumnCaption => "Tür",
        DialogsStringId.DetailsView_SizeColumnCaption => "Boyut",
        DialogsStringId.EmptyViewText => "Bu klasör boş.",
        DialogsStringId.ItemsEnumerationViewText => "Yükleniyor...",
        DialogsStringId.PromptMessagesCaption => "Farklı Kaydet",
        DialogsStringId.OverwritePromptMessage => "{0} zaten var.\nÜzerine yazılsın mı?",
        DialogsStringId.FileNotFoundMessage => "Dosya bulunamadı.\nDosya adını kontrol edip tekrar deneyin.",
        DialogsStringId.PathNotExistsMessage => "Yol bulunamadı.\nYolu kontrol edip tekrar deneyin.",
        DialogsStringId.InvalidFileNameMessage => "Dosya adı geçerli değil.",
        DialogsStringId.MessageBoxCaption => "Hata",
        _ => base.GetLocalizedString(id)
    };
}
