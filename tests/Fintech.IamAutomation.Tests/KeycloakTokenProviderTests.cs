using Fintech.IamAutomation.Tests.Infrastructure;
using Fintech.IamAutomation.Authentication;
using Fintech.IamAutomation.Configuration;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;

namespace Fintech.IamAutomation.Tests;

public sealed class KeycloakTokenProviderTests
{
    [Fact]
    public async Task FakeHandler_ShouldReturnHttp200()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client",
            ClientSecret = "fake-secret"
        };
        
        var options = Options.Create(keycloakOptions);
        
        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new
                        {
                            access_token = "fake-access-token-123",
                            expires_in = 300,
                            token_type = "Bearer",
                            scope = (string?)null
                        })
                    });
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(keycloakOptions.BaseUrl)
        };
        
        var httpClientFactory = new FakeHttpClientFactory(httpClient);
        
        var tokenProvider = new KeycloakTokenProvider(
            httpClientFactory,
            options);

        // Act
        var token = await tokenProvider.GetAccessTokenAsync();
        /*var response = await httpClient.GetAsync(
            "https://fake-keycloak.test");*/

        // Assert
        /*Assert.Equal(
            System.Net.HttpStatusCode.OK,
            response.StatusCode);*/
        Assert.Equal("fake-access-token-123", token);
        Assert.Equal(1, handler.RequestCount);
    }
}