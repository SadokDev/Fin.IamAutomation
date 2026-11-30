namespace Fintech.IamAutomation.Exceptions;

public sealed class KeycloakInvalidResponseException : Exception
{
    public KeycloakInvalidResponseException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}