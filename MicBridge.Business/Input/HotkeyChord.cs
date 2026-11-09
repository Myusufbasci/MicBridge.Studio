namespace MicBridge.Business.Input;

/// <summary>Kısayol değiştirici tuşları; değerler Win32 RegisterHotKey MOD_* sabitleriyle aynıdır.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x1,
    Control = 0x2,
    Shift = 0x4,
    Win = 0x8
}

/// <summary>
/// "Ctrl+Alt+1" gibi bir kısayol metninin ayrıştırılmış hali: değiştiriciler ve Win32 sanal tuş kodu.
/// Genel (sistem çapı) kısayol kaydı için kullanılır.
/// </summary>
public readonly record struct HotkeyChord(HotkeyModifiers Modifiers, int VirtualKey)
{
    /// <summary>Metni ayrıştırır; en az bir değiştirici (F tuşları hariç) ve tek bir ana tuş gerekir.</summary>
    public static bool TryParse(string? text, out HotkeyChord chord)
    {
        chord = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var modifiers = HotkeyModifiers.None;
        int key = 0;
        foreach (var raw in text.Split('+'))
        {
            var part = raw.Trim();
            var modifier = part.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => HotkeyModifiers.Control,
                "ALT" => HotkeyModifiers.Alt,
                "SHIFT" => HotkeyModifiers.Shift,
                "WIN" => HotkeyModifiers.Win,
                _ => HotkeyModifiers.None
            };

            if (modifier != HotkeyModifiers.None)
            {
                if (key != 0 || (modifiers & modifier) != 0) return false;
                modifiers |= modifier;
                continue;
            }

            // Exactly one main key, and it must come last.
            if (key != 0 || !TryParseKey(part, out key)) return false;
        }

        bool isFunctionKey = key is >= 0x70 and <= 0x87;
        if (key == 0 || (modifiers == HotkeyModifiers.None && !isFunctionKey)) return false;

        chord = new HotkeyChord(modifiers, key);
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(KeyName(VirtualKey));
        return string.Join("+", parts);
    }

    private static bool TryParseKey(string part, out int key)
    {
        key = 0;
        var upper = part.ToUpperInvariant();
        if (upper.Length == 1 && upper[0] is >= '0' and <= '9' or >= 'A' and <= 'Z')
            key = upper[0]; // VK_0..VK_9 and VK_A..VK_Z equal their ASCII codes.
        else if (upper.StartsWith('F') && int.TryParse(upper[1..], out var f) && f is >= 1 and <= 24)
            key = 0x70 + f - 1;
        else if (upper.StartsWith("NUM") && int.TryParse(upper[3..], out var n) && n is >= 0 and <= 9)
            key = 0x60 + n;
        return key != 0;
    }

    private static string KeyName(int key) => key switch
    {
        >= 0x70 and <= 0x87 => $"F{key - 0x70 + 1}",
        >= 0x60 and <= 0x69 => $"Num{key - 0x60}",
        _ => ((char)key).ToString()
    };
}
