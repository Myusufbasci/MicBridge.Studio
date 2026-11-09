namespace MicBridge.Core.Interfaces;

using MicBridge.Core.Dtos;

/// <summary>Raporlar için veriyi hazırlayan servis arayüzü.</summary>
public interface IReportService
{
    /// <summary>Tüm ses parçalarını kategoriye ve başlığa göre sıralı döküm satırları olarak döndürür.</summary>
    Task<List<LibraryInventoryRow>> GetLibraryInventoryAsync();

    /// <summary>En çok çalınan 10 parça, etkinlik türü sayıları ve son 20 etkinliği döndürür.</summary>
    Task<UsageReportData> GetUsageReportAsync();
}
