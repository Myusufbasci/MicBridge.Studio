namespace MicBridge.Core.Dtos;

/// <summary>Kütüphane dökümü raporunun bir satırı; EF varlıkları rapora doğrudan bağlanmaz.</summary>
public record LibraryInventoryRow(
    string CategoryName,
    string Title,
    string Tags,
    double DurationSeconds,
    string DurationText,
    string Format,
    long SizeKb,
    int PlayCount);
