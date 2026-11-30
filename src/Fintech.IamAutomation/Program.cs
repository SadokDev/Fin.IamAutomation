using Fintech.IamAutomation.Authentication;
using Fintech.IamAutomation.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using System.Linq;

var builder = Host.CreateApplicationBuilder(args);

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

builder.Services.AddSingleton<
    IKeycloakTokenProvider,
    KeycloakTokenProvider>();

var app = builder.Build();



var tokenProvider = app.Services
    .GetRequiredService<IKeycloakTokenProvider>();

var accessToken = await tokenProvider.GetAccessTokenAsync();

var options = app.Services
    .GetRequiredService<IOptions<KeycloakOptions>>()
    .Value;

Console.WriteLine("Fintech IAM Automation started.");

await app.RunAsync();