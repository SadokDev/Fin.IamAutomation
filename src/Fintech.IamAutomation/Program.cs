using Fintech.IamAutomation.Authentication;
using Fintech.IamAutomation.Configuration;
using Fintech.IamAutomation.Administration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Fintech.IamAutomation.Services;

var builder = Host.CreateApplicationBuilder(args);

// Load Keycloak ClientSecret from Vault Agent rendered file.
var secretFilePath =
    Environment.GetEnvironmentVariable("KEYCLOAK_CLIENT_SECRET_FILE");

if (string.IsNullOrWhiteSpace(secretFilePath))
{
    throw new InvalidOperationException(
        "KEYCLOAK_CLIENT_SECRET_FILE environment variable is not configured.");
}

if (!File.Exists(secretFilePath))
{
    throw new FileNotFoundException(
        "Keycloak ClientSecret file was not found.",
        secretFilePath);
}

// Keycloak configuration
builder.Services
    .AddOptions<KeycloakOptions>()
    .Bind(builder.Configuration.GetSection(KeycloakOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(options => options.IsValidBaseUrl(),
        "Keycloak BaseUrl must be an absolute HTTP or HTTPS URL.")
    .ValidateOnStart();

builder.Services.AddHttpClient(
    KeycloakHttpClientNames.Authentication,
    (serviceProvider, httpClient) =>
    {
        var options = serviceProvider
            .GetRequiredService<IOptions<KeycloakOptions>>()
            .Value;

        httpClient.BaseAddress = new Uri(options.BaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(10);
    });

builder.Services.AddHttpClient(
    KeycloakHttpClientNames.Administration,
    (serviceProvider, httpClient) =>
    {
        var options = serviceProvider
            .GetRequiredService<IOptions<KeycloakOptions>>()
            .Value;

        httpClient.BaseAddress = new Uri(options.BaseUrl);
    });

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddSingleton<
    IKeycloakTokenProvider,
    KeycloakTokenProvider>();

builder.Services.AddSingleton<
    IKeycloakAdminClient,
    KeycloakAdminClient>();

builder.Services.AddSingleton<
    IKeycloakClientSecretProvider>(
    _ => new FileKeycloakClientSecretProvider(secretFilePath));

builder.Services.AddHostedService<KeycloakMonitoringService>();

builder.Services
    .AddOptions<KeycloakMonitoringOptions>()
    .Bind(builder.Configuration.GetSection(
        KeycloakMonitoringOptions.SectionName))
    .Validate(
        options => options.IntervalSeconds > 0,
        "Keycloak monitoring interval must be greater than zero.")
    .ValidateOnStart();

var app = builder.Build();

await app.RunAsync();