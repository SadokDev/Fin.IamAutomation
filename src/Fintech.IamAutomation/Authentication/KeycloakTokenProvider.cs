using Fintech.IamAutomation.Configuration;
using Fintech.IamAutomation.Exceptions;
using Fintech.IamAutomation.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;

namespace Fintech.IamAutomation.Authentication;

public sealed class KeycloakTokenProvider : IKeycloakTokenProvider
{
    private readonly HttpClient _httpClient;
    private readonly KeycloakOptions _options;
    private readonly IKeycloakClientSecretProvider _secretProvider;

    private static readonly TimeSpan TokenExpirationBuffer =
        TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly TimeProvider _timeProvider;

    private sealed record CachedToken(
        string AccessToken,
        DateTimeOffset ExpiresAt);

    private CachedToken? _cachedToken;

    public KeycloakTokenProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<KeycloakOptions> options,
        TimeProvider timeProvider,
        IKeycloakClientSecretProvider secretProvider)
    {
        _httpClient = httpClientFactory.CreateClient(
            KeycloakHttpClientNames.Authentication);

        _options = options.Value;
        _timeProvider = timeProvider;
        _secretProvider = secretProvider;
    }

    public async Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        var cachedToken = Volatile.Read(ref _cachedToken);

        if (IsTokenValid(cachedToken))
            return cachedToken!.AccessToken;

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            cachedToken = Volatile.Read(ref _cachedToken);

            if (IsTokenValid(cachedToken))
                return cachedToken!.AccessToken;

            var newCachedToken = await RequestTokenAsync(cancellationToken);

            Volatile.Write(ref _cachedToken, newCachedToken);

            return newCachedToken.AccessToken;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private bool IsTokenValid(CachedToken? cachedToken)
    {
        return cachedToken is not null
               && _timeProvider.GetUtcNow() <
               cachedToken.ExpiresAt - TokenExpirationBuffer;
    }

    private async Task<CachedToken> RequestTokenAsync(
        CancellationToken cancellationToken)
    {
        var tokenEndpoint =
            $"realms/{_options.Realm}/protocol/openid-connect/token";

        var formData = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _secretProvider.GetClientSecret()
        };

        using var content = new FormUrlEncodedContent(formData);

        var requestStartedAt = _timeProvider.GetUtcNow();

        using var response = await _httpClient.PostAsync(
            tokenEndpoint,
            content,
            cancellationToken);

        await EnsureSuccessfulTokenResponseAsync(
            response,
            cancellationToken);

        KeycloakTokenResponse? tokenResponse;

        try
        {
            tokenResponse = await response.Content
                .ReadFromJsonAsync<KeycloakTokenResponse>(
                    cancellationToken: cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new KeycloakInvalidResponseException(
                "Keycloak returned an invalid JSON token response.",
                ex);
        }

        if (tokenResponse is null ||
            string.IsNullOrWhiteSpace(tokenResponse.AccessToken) ||
            tokenResponse.ExpiresIn <= 0 ||
            !string.Equals(
                tokenResponse.TokenType,
                "Bearer",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new KeycloakInvalidResponseException(
                "Keycloak returned an incomplete or invalid token response.");
        }

        var expiresAt = requestStartedAt.AddSeconds(
            tokenResponse.ExpiresIn);

        return new CachedToken(
            tokenResponse.AccessToken,
            expiresAt);
    }

    private static async Task<KeycloakOAuthErrorResponse?> ReadOAuthErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content
                .ReadFromJsonAsync<KeycloakOAuthErrorResponse>(
                    cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task EnsureSuccessfulTokenResponseAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        if ((int)response.StatusCode is >= 500 and <= 599)
        {
            throw new HttpRequestException(
                $"Keycloak is unavailable. HTTP status: {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        if (response.StatusCode is
            System.Net.HttpStatusCode.BadRequest or
            System.Net.HttpStatusCode.Unauthorized)
        {
            var error = await ReadOAuthErrorAsync(
                response,
                cancellationToken);

            throw new KeycloakAuthenticationException(
                "Keycloak rejected the client authentication request.",
                error?.Error);
        }

        throw new HttpRequestException(
            $"Unexpected HTTP status from Keycloak: {(int)response.StatusCode}.",
            null,
            response.StatusCode);
    }
}