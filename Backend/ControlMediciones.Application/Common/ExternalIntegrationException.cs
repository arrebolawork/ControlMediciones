namespace ControlMediciones.Application.Common;

public sealed class ExternalIntegrationException(string message, int statusCode, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}