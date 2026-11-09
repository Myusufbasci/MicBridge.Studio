using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace MicBridge.UI;

/// <summary>
/// DevExpress'in hazır İngilizce metinlerinden kullanıcının en sık gördüklerini (mesaj kutusu düğmeleri,
/// tablo arama paneli) Türkçeye çevirir. Diğer metinler varsayılan değerlerinde kalır.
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
