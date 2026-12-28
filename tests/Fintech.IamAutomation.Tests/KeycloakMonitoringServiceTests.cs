
using Fintech.IamAutomation.Administration.Models;
using Fintech.IamAutomation.Configuration;
using Fintech.IamAutomation.Services;
using Fintech.IamAutomation.Tests.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Fintech.IamAutomation.Tests;

public sealed class KeycloakMonitoringServiceTests
{
    private static KeycloakMonitoringService CreateService(
        FakeKeycloakAdminClient adminClient,
        FakeTimeProvider timeProvider,
        int intervalSeconds = 300)
    {
        var logger = LoggerFactory
            .Create(builder => { })
            .CreateLogger<KeycloakMonitoringService>();

        return new KeycloakMonitoringService(
            adminClient,
            logger,
            Options.Create(new KeycloakMonitoringOptions
            {
                IntervalSeconds = intervalSeconds
            }),
            timeProvider);
    }

    private static async Task WaitForRequestCountAsync(
        FakeKeycloakAdminClient adminClient,
        int expectedCount)
    {
        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(2));

        while (adminClient.RequestCount < expectedCount)
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRetrieveUsersImmediately()
    {
        // Arrange
        var users = new List<KeycloakUser>
        {
            new()
            {
                Id = "user-1",
                Username = "alice",
                Enabled = true
            }
        };

        var adminClient = new FakeKeycloakAdminClient(
            _ => Task.FromResult<IReadOnlyList<KeycloakUser>>(users));

        var timeProvider = new FakeTimeProvider();
        var service = CreateService(adminClient, timeProvider);

        try
        {
            // Act
            await service.StartAsync(CancellationToken.None);

            await WaitForRequestCountAsync(adminClient, 1);

            // Assert
            Assert.Equal(1, adminClient.RequestCount);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRepeatAfterConfiguredInterval()
    {
        // Arrange
        var adminClient = new FakeKeycloakAdminClient(
            _ => Task.FromResult<IReadOnlyList<KeycloakUser>>([]));

        var timeProvider = new FakeTimeProvider();

        var service = CreateService(
            adminClient,
            timeProvider,
            intervalSeconds: 60);

        try
        {
            // Act
            await service.StartAsync(CancellationToken.None);

            await WaitForRequestCountAsync(adminClient, 1);

            timeProvider.Advance(TimeSpan.FromSeconds(60));

            await WaitForRequestCountAsync(adminClient, 2);

            // Assert
            Assert.Equal(2, adminClient.RequestCount);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ShouldContinueAfterAdministrationFailure()
    {
        // Arrange
        var adminClient = new FakeKeycloakAdminClient(
            _ => Task.FromException<IReadOnlyList<KeycloakUser>>(
                new HttpRequestException("Keycloak unavailable.")));

        var timeProvider = new FakeTimeProvider();

        var service = CreateService(adminClient, timeProvider, 60);

        try
        {
            // Act
            await service.StartAsync(CancellationToken.None);

            await WaitForRequestCountAsync(adminClient, 1);

            timeProvider.Advance(TimeSpan.FromSeconds(60));

            await WaitForRequestCountAsync(adminClient, 2);

            // Assert
            Assert.Equal(2, adminClient.RequestCount);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ShouldStopWhenCancellationIsRequested()
    {
        // Arrange
        var adminClient = new FakeKeycloakAdminClient(
            _ => Task.FromResult<IReadOnlyList<KeycloakUser>>([]));

        var timeProvider = new FakeTimeProvider();

        var service = CreateService(adminClient, timeProvider);

        // Act
        await service.StartAsync(CancellationToken.None);

        await WaitForRequestCountAsync(adminClient, 1);

        await service.StopAsync(CancellationToken.None);

        // Assert
        Assert.Equal(1, adminClient.RequestCount);
    }
}
