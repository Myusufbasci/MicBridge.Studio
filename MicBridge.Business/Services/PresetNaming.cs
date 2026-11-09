namespace MicBridge.Business.Services;

/// <summary>Ses efekti adları için kurallar: adlar büyük/küçük harf duyarsız benzersizdir.</summary>
public static class PresetNaming
{
    private const int MaxLength = 50;

    /// <summary>
    /// Ad zaten varsa " (2)", " (3)" ... ekleyerek benzersiz bir ad döndürür; sonuç 50 karakteri aşmaz.
    /// </summary>
    public static string MakeUnique(string name, IEnumerable<string> existingNames)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var taken = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        var baseName = name.Trim();
        if (!taken.Contains(baseName))
            return baseName;

        for (int n = 2; ; n++)
        {
            var suffix = $" ({n})";
            var candidate = (baseName.Length + suffix.Length > MaxLength ? baseName[..(MaxLength - suffix.Length)].TrimEnd() : baseName) + suffix;
            if (!taken.Contains(candidate))
                return candidate;
        }
    }
}
