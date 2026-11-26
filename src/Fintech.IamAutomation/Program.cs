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

var tasks = Enumerable.Range(1, 10)
    .Select(_ => tokenProvider.GetAccessTokenAsync());

var tokens = await Task.WhenAll(tasks);

Console.WriteLine($"Number of requests: {tokens.Length}");

Console.WriteLine(
    $"Distinct tokens: {tokens.Distinct().Count()}");

//var firstToken = await tokenProvider.GetAccessTokenAsync();

//var secondToken = await tokenProvider.GetAccessTokenAsync();

//Console.WriteLine(
    //$"Same token instance: {firstToken == secondToken}");

var accessToken = await tokenProvider.GetAccessTokenAsync();

//Console.WriteLine(
    //$"Authentication successful. Token length: {accessToken.Length}");
    Console.WriteLine("Authentication successful.");

var options = app.Services
    .GetRequiredService<IOptions<KeycloakOptions>>()
    .Value;

Console.WriteLine("Fintech IAM Automation started.");

await app.RunAsync();