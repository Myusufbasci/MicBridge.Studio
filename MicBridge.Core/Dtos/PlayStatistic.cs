namespace MicBridge.Core.Dtos;

/// <summary>
/// Bir ses parçasının toplam çalınma sayısı (raporlar için).
/// </summary>
public record PlayStatistic(int AudioTrackId, string Title, int PlayCount);
