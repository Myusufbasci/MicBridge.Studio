namespace MicBridge.Core.Dtos;

/// <summary>
/// Sistemde algılanan giriş veya çıkış ses aygıtı bilgilerini taşır.
/// </summary>
public record AudioDeviceInfo(string Id, string Name, bool IsVirtualCable);
