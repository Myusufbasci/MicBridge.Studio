namespace MicBridge.Core.Dtos;

/// <summary>
/// Doğal dille yapılan arama sonucunda AI tarafından seçilen ses parçası kimliği ve gerekçesi.
/// </summary>
public record AiSearchResult(int? AudioTrackId, string Reason);
