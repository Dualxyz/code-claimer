namespace HttpClientWrapper.Tests.Helpers;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> _queue;
    public HttpRequestMessage? LastRequest { get; private set; }

    public FakeHttpMessageHandler(HttpResponseMessage response)
        => _queue = new Queue<HttpResponseMessage>([response]);

    public FakeHttpMessageHandler(IEnumerable<HttpResponseMessage> responses)
        => _queue = new Queue<HttpResponseMessage>(responses);

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        HttpResponseMessage next = _queue.Count > 1 ? _queue.Dequeue() : _queue.Peek();
        return Task.FromResult(next);
    }
}
