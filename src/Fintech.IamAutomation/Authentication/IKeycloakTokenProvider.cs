namespace Fintech.IamAutomation.Authentication;

public interface IKeycloakTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}