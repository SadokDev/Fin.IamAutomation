namespace Fintech.IamAutomation.Configuration;

public sealed class KeycloakMonitoringOptions
{
    public const string SectionName = "KeycloakMonitoring";

    public int IntervalSeconds { get; init; } = 300;
}