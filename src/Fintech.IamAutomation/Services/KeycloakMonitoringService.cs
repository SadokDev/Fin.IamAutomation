using Fintech.IamAutomation.Administration;
using Fintech.IamAutomation.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fintech.IamAutomation.Services;

public sealed class KeycloakMonitoringService : BackgroundService
{
    private readonly IKeycloakAdminClient _adminClient;
    private readonly ILogger<KeycloakMonitoringService> _logger;
    private readonly TimeSpan _interval;
    private readonly TimeProvider _timeProvider;

    public KeycloakMonitoringService(
        IKeycloakAdminClient adminClient,
        ILogger<KeycloakMonitoringService> logger,
        IOptions<KeycloakMonitoringOptions> options,
        TimeProvider timeProvider)
    {
        _adminClient = adminClient;
        _logger = logger;
        _interval = TimeSpan.FromSeconds(
            options.Value.IntervalSeconds);
        _timeProvider = timeProvider;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Keycloak monitoring service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var users = await _adminClient.GetUsersAsync(
                    stoppingToken);

                _logger.LogInformation(
                    "Keycloak monitoring completed. Users retrieved: {UserCount}",
                    users.Count);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Keycloak monitoring failed.");
            }

            try
            {
                await Task.Delay(_interval, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation(
            "Keycloak monitoring service stopped.");
    }
}