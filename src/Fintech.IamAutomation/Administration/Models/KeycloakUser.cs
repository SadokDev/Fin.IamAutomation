namespace Fintech.IamAutomation.Administration.Models;

public sealed class KeycloakUser
{
    public string Id { get; init; } = string.Empty;

    public string Username { get; init; } = string.Empty;

    public string? FirstName { get; init; }

    public string? LastName { get; init; }

    public string? Email { get; init; }

    public bool Enabled { get; init; }
}