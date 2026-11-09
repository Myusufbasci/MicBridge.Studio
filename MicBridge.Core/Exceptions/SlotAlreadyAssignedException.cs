namespace MicBridge.Core.Exceptions;

/// <summary>
/// Bir soundboard slotuna zaten atanmış bir ses varken çakışma yaşandığında fırlatılır.
/// </summary>
public class SlotAlreadyAssignedException : MicBridgeException
{
    /// <summary>
    /// Çakışmaya neden olan slot numarası (1-32).
    /// </summary>
    public int SlotNumber { get; }

    public SlotAlreadyAssignedException(int slotNumber)
        : base($"Slot {slotNumber} zaten bir ses parçasına atanmış.")
    {
        SlotNumber = slotNumber;
    }

    public SlotAlreadyAssignedException(int slotNumber, string userMessage)
        : base(userMessage)
    {
        SlotNumber = slotNumber;
    }
}
