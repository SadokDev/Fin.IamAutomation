using Fintech.IamAutomation.Tests.Infrastructure;
using Fintech.IamAutomation.Authentication;
using Fintech.IamAutomation.Configuration;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Time.Testing;
using Fintech.IamAutomation.Exceptions;
using System.Text.Json;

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
            ClientId = "test-client"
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
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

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

    [Fact]
    public async Task GetAccessTokenAsync_ShouldReuseCachedToken()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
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
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));
        
        // Act
        var token1 = await tokenProvider.GetAccessTokenAsync();
        var token2 = await tokenProvider.GetAccessTokenAsync();
        
        // Assert
        Assert.Equal("fake-access-token-123", token1);
        Assert.Equal(token1, token2);
        Assert.Equal(1, handler.RequestCount);
    }
    
    [Fact]
    public async Task GetAccessTokenAsync_ShouldRefreshExpiredToken()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };

        var options = Options.Create(keycloakOptions);
        
        var responseCount = 0;
        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                responseCount++;

                var accessToken = responseCount == 1
                    ? "fake-token-1"
                    : "fake-token-2";

                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new
                        {
                            access_token = accessToken,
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
        
        var fakeTimeProvider = new FakeTimeProvider();
        
        var tokenProvider = new KeycloakTokenProvider(
            httpClientFactory,
            options,
            fakeTimeProvider,
            new FakeKeycloakClientSecretProvider("fake-secret"));
        
        // Act
        var token1 = await tokenProvider.GetAccessTokenAsync();
        fakeTimeProvider.Advance(TimeSpan.FromSeconds(271));
        var token2 = await tokenProvider.GetAccessTokenAsync();
        
        // Assert
        Assert.Equal("fake-token-1", token1);
        Assert.Equal("fake-token-2", token2);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task GetAccessTokenAsync_ShouldRequestTokenOnlyOnce_WhenCalledConcurrently()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };
        
        var options = Options.Create(keycloakOptions);
        
        var releaseResponse = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requestReceived = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var handler = new FakeHttpMessageHandler(async (_, cancellationToken) =>
        {
            requestReceived.TrySetResult(true);
            await releaseResponse.Task.WaitAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    access_token = "fake-access-token-123",
                    expires_in = 300,
                    token_type = "Bearer",
                    scope = (string?)null
                })
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(keycloakOptions.BaseUrl)
        };
        
        var httpClientFactory = new FakeHttpClientFactory(httpClient);
        
        var tokenProvider = new KeycloakTokenProvider(
            httpClientFactory,
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));
        
        // Act
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => tokenProvider.GetAccessTokenAsync())
            .ToArray();

        await requestReceived.Task;

        releaseResponse.SetResult(true);

        var tokens = await Task.WhenAll(tasks);
        
        // Assert
        Assert.Equal(10, tokens.Length);

        Assert.All(tokens, token =>
            Assert.Equal("fake-access-token-123", token));

        Assert.Equal(1, handler.RequestCount);
    }
    
    
    [Fact]
    public async Task GetAccessTokenAsync_ShouldThrowAuthenticationException_WhenHttp400()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };

        var options = Options.Create(keycloakOptions);

        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.BadRequest)
                    {
                        Content = JsonContent.Create(new
                        {
                            error = "invalid_client",
                            error_description = "Invalid client credentials"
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
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

        // Act
        var exception = await Assert.ThrowsAsync<KeycloakAuthenticationException>(
            () => tokenProvider.GetAccessTokenAsync());

        // Assert
        Assert.Equal("invalid_client", exception.ErrorCode);
        Assert.Equal(1, handler.RequestCount);
    }
    
    
    [Fact]
    public async Task GetAccessTokenAsync_ShouldThrowAuthenticationException_WhenHttp401()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };

        var options = Options.Create(keycloakOptions);

        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.Unauthorized)
                    {
                        Content = JsonContent.Create(new
                        {
                            error = "unauthorized_client",
                            error_description = "Client is not authorized"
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
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

        // Act
        var exception = await Assert.ThrowsAsync<KeycloakAuthenticationException>(
            () => tokenProvider.GetAccessTokenAsync());

        // Assert
        Assert.Equal("unauthorized_client", exception.ErrorCode);
        Assert.Equal(1, handler.RequestCount);
    }
    
    
    [Fact]
    public async Task GetAccessTokenAsync_ShouldThrowHttpRequestException_WhenHttp500()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };

        var options = Options.Create(keycloakOptions);

        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.InternalServerError));
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(keycloakOptions.BaseUrl)
        };

        var httpClientFactory = new FakeHttpClientFactory(httpClient);

        var tokenProvider = new KeycloakTokenProvider(
            httpClientFactory,
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

        // Act
        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => tokenProvider.GetAccessTokenAsync());

        // Assert
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            exception.StatusCode);

        Assert.Equal(1, handler.RequestCount);
    }
    
    
    [Fact]
    public async Task GetAccessTokenAsync_ShouldThrowInvalidResponseException_WhenJsonIsMalformed()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };

        var options = Options.Create(keycloakOptions);

        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{ invalid json")
                    });
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(keycloakOptions.BaseUrl)
        };

        var httpClientFactory = new FakeHttpClientFactory(httpClient);

        var tokenProvider = new KeycloakTokenProvider(
            httpClientFactory,
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

        // Act
        var exception = await Assert.ThrowsAsync<KeycloakInvalidResponseException>(
            () => tokenProvider.GetAccessTokenAsync());

        // Assert
        Assert.IsType<JsonException>(exception.InnerException);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task GetAccessTokenAsync_ShouldThrowInvalidResponseException_WhenAccessTokenIsEmpty()
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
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
                            access_token = "",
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
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

        // Act
        var exception = await Assert.ThrowsAsync<KeycloakInvalidResponseException>(
            () => tokenProvider.GetAccessTokenAsync());

        // Assert
        Assert.Null(exception.InnerException);
        Assert.Equal(1, handler.RequestCount);
    }

    
    [Theory]
    [InlineData("""{"access_token":"fake-token","expires_in":0,"token_type":"Bearer"}""")]
    [InlineData("""{"access_token":"fake-token","expires_in":300,"token_type":"Basic"}""")]
    [InlineData("null")]
    public async Task GetAccessTokenAsync_ShouldThrowInvalidResponseException_WhenTokenResponseIsInvalid(
        string jsonResponse)
    {
        // Arrange
        var keycloakOptions = new KeycloakOptions
        {
            BaseUrl = "http://localhost:8080/",
            Realm = "fintech",
            ClientId = "test-client"
        };

        var options = Options.Create(keycloakOptions);

        var handler = new FakeHttpMessageHandler(
            (_, _) =>
            {
                return Task.FromResult(
                    new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(
                            jsonResponse,
                            System.Text.Encoding.UTF8,
                            "application/json")
                    });
            });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(keycloakOptions.BaseUrl)
        };

        var httpClientFactory = new FakeHttpClientFactory(httpClient);

        var tokenProvider = new KeycloakTokenProvider(
            httpClientFactory,
            options,
            TimeProvider.System,
            new FakeKeycloakClientSecretProvider("fake-secret"));

        // Act
        var exception = await Assert.ThrowsAsync<KeycloakInvalidResponseException>(
            () => tokenProvider.GetAccessTokenAsync());

        // Assert
        Assert.Null(exception.InnerException);
        Assert.Equal(1, handler.RequestCount);
    }

    
[Fact]
public async Task GetAccessTokenAsync_ShouldPropagateCancellation_AndAllowRetry()
{
    // Arrange
    var keycloakOptions = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var options = Options.Create(keycloakOptions);

    var requestCount = 0;

    var handler = new FakeHttpMessageHandler(
        async (_, cancellationToken) =>
        {
            var currentRequest = Interlocked.Increment(ref requestCount);

            if (currentRequest == 1)
            {
                await Task.Delay(
                    Timeout.Infinite,
                    cancellationToken);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    access_token = "fake-access-token-retry",
                    expires_in = 300,
                    token_type = "Bearer",
                    scope = (string?)null
                })
            };
        });

    using var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(keycloakOptions.BaseUrl)
    };

    var httpClientFactory = new FakeHttpClientFactory(httpClient);

    var tokenProvider = new KeycloakTokenProvider(
        httpClientFactory,
        options,
        TimeProvider.System,
        new FakeKeycloakClientSecretProvider("fake-secret"));

    using var cancellationTokenSource = new CancellationTokenSource();

    // Act - first canceled request
    var firstRequest = tokenProvider.GetAccessTokenAsync(
        cancellationTokenSource.Token);

    await cancellationTokenSource.CancelAsync();

    // Assert - propagate cancellation
    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => firstRequest);

    // Act - new attempt
    var token = await tokenProvider.GetAccessTokenAsync();

    // Assert
    Assert.Equal("fake-access-token-retry", token);
    Assert.Equal(2, handler.RequestCount);
}

[Fact]
public async Task GetAccessTokenAsync_ShouldThrowOperationCanceledException_WhenHttpClientTimeoutExpires()
{
    // Arrange
    var keycloakOptions = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var options = Options.Create(keycloakOptions);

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
        BaseAddress = new Uri(keycloakOptions.BaseUrl),
        Timeout = TimeSpan.FromSeconds(1)
    };

    var httpClientFactory = new FakeHttpClientFactory(httpClient);

    var tokenProvider = new KeycloakTokenProvider(
        httpClientFactory,
        options,
        TimeProvider.System,
        new FakeKeycloakClientSecretProvider("fake-secret"));

    using var cancellationTokenSource = new CancellationTokenSource();

    // Act
    var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => tokenProvider.GetAccessTokenAsync(
            cancellationTokenSource.Token));

    // Assert
    Assert.False(cancellationTokenSource.IsCancellationRequested);
    Assert.IsType<TimeoutException>(exception.InnerException);
    Assert.Equal(1, handler.RequestCount);
}


[Theory]
[InlineData(HttpStatusCode.BadRequest)]
[InlineData(HttpStatusCode.Unauthorized)]
public async Task GetAccessTokenAsync_ShouldThrowAuthenticationException_WhenErrorResponseJsonIsMalformed(
    HttpStatusCode statusCode)
{
    // Arrange
    var keycloakOptions = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var options = Options.Create(keycloakOptions);

    var handler = new FakeHttpMessageHandler(
        (_, _) =>
        {
            return Task.FromResult(
                new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent("{ invalid json")
                });
        });

    using var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(keycloakOptions.BaseUrl)
    };

    var httpClientFactory = new FakeHttpClientFactory(httpClient);

    var tokenProvider = new KeycloakTokenProvider(
        httpClientFactory,
        options,
        TimeProvider.System,
        new FakeKeycloakClientSecretProvider("fake-secret"));

    // Act
    var exception = await Assert.ThrowsAsync<KeycloakAuthenticationException>(
        () => tokenProvider.GetAccessTokenAsync());

    // Assert
    Assert.Null(exception.ErrorCode);
    Assert.Equal(1, handler.RequestCount);
}


[Fact]
public async Task GetAccessTokenAsync_ShouldPropagateCancellation_WhenWaitingForSemaphore()
{
    // Arrange
    var keycloakOptions = new KeycloakOptions
    {
        BaseUrl = "http://localhost:8080/",
        Realm = "fintech",
        ClientId = "test-client"
    };

    var options = Options.Create(keycloakOptions);

    // Signals that the first HTTP request has reached the handler.
    var requestReceived = new TaskCompletionSource<bool>(
        TaskCreationOptions.RunContinuationsAsynchronously);

    // Controls when the first HTTP request can complete.
    var releaseResponse = new TaskCompletionSource<bool>(
        TaskCreationOptions.RunContinuationsAsynchronously);

    var handler = new FakeHttpMessageHandler(
        async (_, cancellationToken) =>
        {
            requestReceived.TrySetResult(true);

            await releaseResponse.Task.WaitAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    access_token = "fake-access-token-123",
                    expires_in = 300,
                    token_type = "Bearer",
                    scope = (string?)null
                })
            };
        });

    using var httpClient = new HttpClient(handler)
    {
        BaseAddress = new Uri(keycloakOptions.BaseUrl)
    };

    var httpClientFactory = new FakeHttpClientFactory(httpClient);

    var tokenProvider = new KeycloakTokenProvider(
        httpClientFactory,
        options,
        TimeProvider.System,
        new FakeKeycloakClientSecretProvider("fake-secret"));

    using var cancellationTokenSource = new CancellationTokenSource();

    // Act 1: First request acquires the semaphore.
    var firstRequest = tokenProvider.GetAccessTokenAsync();

    // Wait until the first request reaches the HTTP handler.
    await requestReceived.Task;

    // Act 2: Second request attempts to acquire the semaphore.
    var secondRequest = tokenProvider.GetAccessTokenAsync(
        cancellationTokenSource.Token);

    // Cancel the second request.
    await cancellationTokenSource.CancelAsync();

    // Assert 1: Second request is canceled while waiting for the semaphore.
    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => secondRequest);

    // Assert 2: Only the first request reached the HTTP handler.
    Assert.Equal(1, handler.RequestCount);

    // Act 3: Allow the first HTTP request to complete.
    releaseResponse.SetResult(true);

    var firstToken = await firstRequest;

    // Assert 3: First request completes successfully.
    Assert.Equal("fake-access-token-123", firstToken);
    Assert.Equal(1, handler.RequestCount);
}


}