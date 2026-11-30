using System.Text.Json.Serialization;

namespace Fintech.IamAutomation.Models;

public sealed class KeycloakOAuthErrorResponse
{
    [JsonPropertyName("error")]
    public string? Error { get; init; }

    [JsonPropertyName("error_description")]
    public string? ErrorDescription { get; init; }
}