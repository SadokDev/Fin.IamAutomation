
using Fintech.IamAutomation.Administration;
using Fintech.IamAutomation.Configuration;
using Fintech.IamAutomation.Tests.Infrastructure;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;

namespace Fintech.IamAutomation.Tests;

public sealed class KeycloakAdminClientTests
{
    [Fact]
    public async Task GetUsersAsync_ShouldReturnUsersWithBearerToken()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client",
        };

        var tokenProvider = new FakeKeycloakTokenProvider();

        HttpRequestMessage? capturedRequest = null;

        var handler = new FakeHttpMessageHandler(
            (request, _) =>
            {
                capturedRequest = request;

                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new[]
                        {
                            new
                            {
                                id = "user-123",
                                username = "alice",
                                firstName = "Alice",
                                lastName = "Martin",
                                email = "alice@example.com",
                                enabled = true
                            }
                        })
                    });
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(keycloakOptions.BaseUrl)
        };

        var httpClientFactory = new FakeHttpClientFactory(httpClient);

        var adminClient = new KeycloakAdminClient(
            httpClientFactory,
            tokenProvider,
            Options.Create(keycloakOptions));

        // Act
        var users = await adminClient.GetUsersAsync();

        // Assert
        Assert.Single(users);

        var user = users[0];

        Assert.Equal("user-123", user.Id);
        Assert.Equal("alice", user.Username);
        Assert.Equal("Alice", user.FirstName);
        Assert.Equal("Martin", user.LastName);
        Assert.Equal("alice@example.com", user.Email);
        Assert.True(user.Enabled);

        Assert.Equal(1, tokenProvider.RequestCount);
        Assert.Equal(1, handler.RequestCount);

        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Get, capturedRequest.Method);

        Assert.Equal(
            "Bearer",
            capturedRequest.Headers.Authorization?.Scheme);

        Assert.Equal(
            "fake-access-token",
            capturedRequest.Headers.Authorization?.Parameter);

        Assert.Equal(
            "/admin/realms/fintech/users",
            capturedRequest.RequestUri?.AbsolutePath);
    }
    
[Fact]
public async Task GetUsersAsync_ShouldReturnEmptyList_WhenNoUsersExist()
{
    // Arrange
    var options = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var tokenProvider = new FakeKeycloakTokenProvider();

    var handler = new FakeHttpMessageHandler(
        (_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(
                    Array.Empty<object>())
            }));

    using var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(options.BaseUrl)
    };

    var adminClient = new KeycloakAdminClient(
        new FakeHttpClientFactory(httpClient),
        tokenProvider,
        Options.Create(options));

    // Act
    var users = await adminClient.GetUsersAsync();

    // Assert
    Assert.Empty(users);
    Assert.Equal(1, handler.RequestCount);
    Assert.Equal(1, tokenProvider.RequestCount);
}

[Fact]
public async Task GetUsersAsync_ShouldThrowHttpRequestException_WhenKeycloakReturns500()
{
    // Arrange
    var options = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var tokenProvider = new FakeKeycloakTokenProvider();

    var handler = new FakeHttpMessageHandler(
        (_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.InternalServerError)));

    using var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(options.BaseUrl)
    };

    var adminClient = new KeycloakAdminClient(
        new FakeHttpClientFactory(httpClient),
        tokenProvider,
        Options.Create(options));

    // Act
    var exception = await Assert.ThrowsAsync<HttpRequestException>(
        () => adminClient.GetUsersAsync());

    // Assert
    Assert.Equal(
        HttpStatusCode.InternalServerError,
        exception.StatusCode);

    Assert.Equal(1, handler.RequestCount);
    Assert.Equal(1, tokenProvider.RequestCount);
}

[Fact]
public async Task GetUsersAsync_ShouldPropagateCancellation()
{
    // Arrange
    var options = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var tokenProvider = new FakeKeycloakTokenProvider();

    var handler = new FakeHttpMessageHandler(
        async (_, cancellationToken) =>
        {
            await Task.Delay(
                Timeout.Infinite,
                cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK);
        });

    using var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(options.BaseUrl)
    };

    var adminClient = new KeycloakAdminClient(
        new FakeHttpClientFactory(httpClient),
        tokenProvider,
        Options.Create(options));

    using var cancellationTokenSource =
        new CancellationTokenSource();

    // Act
    var request = adminClient.GetUsersAsync(
        cancellationTokenSource.Token);

    await cancellationTokenSource.CancelAsync();

    // Assert
    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => request);

    Assert.Equal(1, handler.RequestCount);
    Assert.Equal(1, tokenProvider.RequestCount);
}

}
