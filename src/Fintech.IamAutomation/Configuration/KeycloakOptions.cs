using System.ComponentModel.DataAnnotations;

namespace Fintech.IamAutomation.Configuration;

public sealed class KeycloakOptions
{
    public const string SectionName = "Keycloak";
    [Required]
    public string BaseUrl { get; init; } = string.Empty;
    [Required]
    public string Realm { get; init; } = string.Empty;
    [Required]
    public string ClientId { get; init; } = string.Empty;
    [Required]
    public string ClientSecret { get; init; } = string.Empty;
    
    public bool IsValidBaseUrl(){
        return Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp
                   || uri.Scheme == Uri.UriSchemeHttps);
    }
    
}