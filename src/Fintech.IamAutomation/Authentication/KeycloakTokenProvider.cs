using Fintech.IamAutomation.Configuration;
using Fintech.IamAutomation.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;

namespace Fintech.IamAutomation.Authentication;

public sealed class KeycloakTokenProvider : IKeycloakTokenProvider
{
    private readonly HttpClient _httpClient;
    private readonly KeycloakOptions _options;
    
    private static readonly TimeSpan TokenExpirationBuffer =
        TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public KeycloakTokenProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<KeycloakOptions> options)
    {
        _httpClient = httpClientFactory.CreateClient(
            KeycloakHttpClientNames.Authentication);

        _options = options.Value;
    }
    
    public async Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        if (IsTokenValid())
            return _accessToken!;

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (IsTokenValid())
                return _accessToken!;

            var tokenResponse = await RequestTokenAsync(cancellationToken);

            _accessToken = tokenResponse.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow
                .AddSeconds(tokenResponse.ExpiresIn);

            return _accessToken;
        }
        finally
        {
            _semaphore.Release();
        }
    }
    private bool IsTokenValid()
    {
        return !string.IsNullOrWhiteSpace(_accessToken)
               && DateTimeOffset.UtcNow <
               _expiresAt - TokenExpirationBuffer;
    }
    
    private async Task<KeycloakTokenResponse> RequestTokenAsync(
        CancellationToken cancellationToken)
    {
        var tokenEndpoint =
            $"realms/{_options.Realm}/protocol/openid-connect/token";

        var formData = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret
        };

        using var content = new FormUrlEncodedContent(formData);

        using var response = await _httpClient.PostAsync(
            tokenEndpoint,
            content,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var tokenResponse = await response.Content
            .ReadFromJsonAsync<KeycloakTokenResponse>(
                cancellationToken: cancellationToken);

        if (tokenResponse is null ||
            string.IsNullOrWhiteSpace(tokenResponse.AccessToken) ||
            tokenResponse.ExpiresIn <= 0)
        {
            throw new InvalidOperationException(
                "Keycloak returned an invalid token response.");
        }

        return tokenResponse;
    }
}