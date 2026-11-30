namespace Fintech.IamAutomation.Tests.Infrastructure;

public sealed class FakeHttpClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;
    
    public FakeHttpClientFactory(HttpClient client)
    {
        _client = client;
    }

    public HttpClient CreateClient(string name)
    {
        return _client;
    }
}