namespace Fintech.IamAutomation.Exceptions;

public sealed class KeycloakAuthenticationException : Exception
{
    public string? ErrorCode { get; }

    public KeycloakAuthenticationException(
        string message,
        string? errorCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}