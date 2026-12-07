using System;

namespace MicBridge.Core.Exceptions;

/// <summary>
/// Thrown when the Google Gemini AI service is unconfigured, unreachable, or returns an invalid payload.
/// </summary>
public sealed class AiServiceUnavailableException : MicBridgeException
{
    public int? StatusCode { get; }

    public AiServiceUnavailableException(string message, int? statusCode = null)
        : base(message, "AI_SERVICE_UNAVAILABLE")
    {
        StatusCode = statusCode;
    }

    public AiServiceUnavailableException(string message, Exception innerException, int? statusCode = null)
        : base(message, innerException, "AI_SERVICE_UNAVAILABLE")
    {
        StatusCode = statusCode;
    }
}
