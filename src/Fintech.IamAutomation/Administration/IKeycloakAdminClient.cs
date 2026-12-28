using Fintech.IamAutomation.Administration.Models;

namespace Fintech.IamAutomation.Administration;

public interface IKeycloakAdminClient
{
    Task<IReadOnlyList<KeycloakUser>> GetUsersAsync(
        CancellationToken cancellationToken = default);
}