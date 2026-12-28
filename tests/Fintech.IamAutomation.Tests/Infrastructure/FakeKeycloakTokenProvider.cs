using Fintech.IamAutomation.Authentication;

namespace Fintech.IamAutomation.Tests.Infrastructure;

public sealed class FakeKeycloakTokenProvider : IKeycloakTokenProvider
{
    public int RequestCount { get; private set; }

    public Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        RequestCount++;

        return Task.FromResult("fake-access-token");
    }
}