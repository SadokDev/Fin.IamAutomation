using Fintech.IamAutomation.Administration;
using Fintech.IamAutomation.Administration.Models;

namespace Fintech.IamAutomation.Tests.Infrastructure;

public sealed class FakeKeycloakAdminClient : IKeycloakAdminClient
{
    private readonly Func<CancellationToken, Task<IReadOnlyList<KeycloakUser>>> _response;

    public int RequestCount { get; private set; }

    public FakeKeycloakAdminClient(
        Func<CancellationToken, Task<IReadOnlyList<KeycloakUser>>> response)
    {
        _response = response;
    }

    public async Task<IReadOnlyList<KeycloakUser>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        RequestCount++;
        return await _response(cancellationToken);
    }
}