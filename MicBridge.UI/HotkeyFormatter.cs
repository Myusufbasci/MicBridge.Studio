namespace MicBridge.UI;

/// <summary>Klavye tuşlarını slotlarda saklanan kısayol metnine (örn. "Ctrl+1", "F5") çevirir.</summary>
internal static class HotkeyFormatter
{
    /// <summary>Yalnızca değiştirici tuşa basıldıysa null döner.</summary>
    public static string? Format(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (key is Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
            return null;

        var parts = new List<string>(4);
        if ((keyData & Keys.Control) != 0) parts.Add("Ctrl");
        if ((keyData & Keys.Alt) != 0) parts.Add("Alt");
        if ((keyData & Keys.Shift) != 0) parts.Add("Shift");
        parts.Add(key switch
        {
            >= Keys.D0 and <= Keys.D9 => ((int)(key - Keys.D0)).ToString(),
            >= Keys.NumPad0 and <= Keys.NumPad9 => "Num" + (int)(key - Keys.NumPad0),
            _ => key.ToString()
        });
        return string.Join("+", parts);
    }
}
