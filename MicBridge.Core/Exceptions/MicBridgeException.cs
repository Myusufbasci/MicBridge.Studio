using System;

namespace MicBridge.Core.Exceptions;

/// <summary>
/// Base domain exception for all MicBridge Studio business and validation errors.
/// </summary>
public class MicBridgeException : Exception
{
    public string ErrorCode { get; }

    public MicBridgeException(string message, string errorCode = "MICBRIDGE_ERROR")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public MicBridgeException(string message, Exception innerException, string errorCode = "MICBRIDGE_ERROR")
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
