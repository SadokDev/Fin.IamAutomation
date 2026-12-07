namespace Fintech.IamAutomation.Tests.Infrastructure;

public class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage,CancellationToken, Task<HttpResponseMessage>> _responseFactory;
    
    private int _requestCount;

    public int RequestCount => Volatile.Read(ref _requestCount);

    public FakeHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory)
    {
        _responseFactory = responseFactory;
    }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requestCount);
        return _responseFactory(request, cancellationToken);
    }
}