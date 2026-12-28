using Fintech.IamAutomation.Authentication;
using Fintech.IamAutomation.Configuration;
using Fintech.IamAutomation.Administration.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Fintech.IamAutomation.Administration;

public sealed class KeycloakAdminClient : IKeycloakAdminClient
{
    private readonly HttpClient _httpClient;
    private readonly IKeycloakTokenProvider _tokenProvider;
    private readonly KeycloakOptions _options;

    public KeycloakAdminClient(
        IHttpClientFactory httpClientFactory,
        IKeycloakTokenProvider tokenProvider,
        Microsoft.Extensions.Options.IOptions<KeycloakOptions> options)
    {
        _httpClient = httpClientFactory.CreateClient(
            KeycloakHttpClientNames.Administration);

        _tokenProvider = tokenProvider;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<KeycloakUser>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var accessToken = await _tokenProvider.GetAccessTokenAsync(
            cancellationToken);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"admin/realms/{_options.Realm}/users");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var users = await response.Content.ReadFromJsonAsync<List<KeycloakUser>>(
            cancellationToken: cancellationToken);

        return users ?? [];
    }
}