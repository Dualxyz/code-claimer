using HttpClientWrapper.Tests.Helpers;

namespace HttpClientWrapper.Tests.Http;

public sealed class WrappedHttpClientTests
{
    private sealed record SampleDto(int Id, string Name);

    private static IWrappedHttpClient BuildClient(FakeHttpMessageHandler handler) =>
        new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithHttpMessageHandler(handler)
            .Build();

    private static IWrappedHttpClient BuildClientWithRetry(FakeHttpMessageHandler handler, int retries = 2) =>
        new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithRetry(count: retries, delay: TimeSpan.FromMilliseconds(1))
            .WithHttpMessageHandler(handler)
            .Build();

    [Fact]
    public async Task GetAsync_Returns200_Deserialized()
    {
        string json = """{"id":1,"name":"Alice"}""";
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpResult<SampleDto> result = await client.GetAsync<SampleDto>("items/1");

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Data?.Id);
        Assert.Equal("Alice", result.Data?.Name);
    }

    [Fact]
    public async Task GetAsync_Returns404_Fail()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("Not Found")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpResult<SampleDto> result = await client.GetAsync<SampleDto>("items/999");

        Assert.False(result.IsSuccess);
        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        Assert.Contains("404", result.ErrorMessage);
    }

    [Fact]
    public async Task GetAsync_ReturnsString_WhenTIsString()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("raw body", Encoding.UTF8, "text/plain")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpResult<string> result = await client.GetAsync<string>("raw");

        Assert.True(result.IsSuccess);
        Assert.Equal("raw body", result.Data);
    }

    [Fact]
    public async Task PostAsync_SendsJsonBody()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = new StringContent("""{"id":5,"name":"Bob"}""", Encoding.UTF8, "application/json")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        SampleDto body = new(0, "Bob");
        HttpResult<SampleDto> result = await client.PostAsync<SampleDto>("items", body);

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpMethod.Post, handler.LastRequest?.Method);
        string? contentType = handler.LastRequest?.Content?.Headers.ContentType?.MediaType;
        Assert.Equal("application/json", contentType);
        string? sentBody = await handler.LastRequest!.Content!.ReadAsStringAsync();
        Assert.Contains("Bob", sentBody);
    }

    [Fact]
    public async Task PutAsync_SendsJsonBody()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":1,"name":"Updated"}""", Encoding.UTF8, "application/json")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        SampleDto body = new(1, "Updated");
        HttpResult<SampleDto> result = await client.PutAsync<SampleDto>("items/1", body);

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpMethod.Put, handler.LastRequest?.Method);
    }

    [Fact]
    public async Task PatchAsync_SendsJsonBody()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":1,"name":"Patched"}""", Encoding.UTF8, "application/json")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        SampleDto body = new(1, "Patched");
        HttpResult<SampleDto> result = await client.PatchAsync<SampleDto>("items/1", body);

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpMethod.Patch, handler.LastRequest?.Method);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsString()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("deleted", Encoding.UTF8, "text/plain")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpResult<string> result = await client.DeleteAsync("items/1");

        Assert.True(result.IsSuccess);
        Assert.Equal("deleted", result.Data);
        Assert.Equal(HttpMethod.Delete, handler.LastRequest?.Method);
    }

    [Fact]
    public async Task DeleteAsync_Generic_Returns204()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.NoContent)
        {
            Content = new StringContent("", Encoding.UTF8, "application/json")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpResult<string> result = await client.DeleteAsync<string>("items/1");

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
    }

    [Fact]
    public async Task SendAsync_CustomRequest()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("done", Encoding.UTF8, "text/plain")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpRequestMessage request = new(HttpMethod.Get, "https://api.example.com/custom");
        HttpResult<string> result = await client.SendAsync<string>(request);

        Assert.True(result.IsSuccess);
        Assert.Equal("done", result.Data);
    }

    [Fact]
    public async Task RetryOn500_EventuallySucceeds()
    {
        FakeHttpMessageHandler handler = new(new[]
        {
            new HttpResponseMessage(HttpStatusCode.InternalServerError)
                { Content = new StringContent("error") },
            new HttpResponseMessage(HttpStatusCode.InternalServerError)
                { Content = new StringContent("error") },
            new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent("ok", Encoding.UTF8, "text/plain") }
        });
        using IWrappedHttpClient client = BuildClientWithRetry(handler, retries: 2);

        HttpResult<string> result = await client.GetAsync<string>("path");

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Data);
    }

    [Fact]
    public async Task RetryOn429_EventuallySucceeds()
    {
        FakeHttpMessageHandler handler = new(new[]
        {
            new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                { Content = new StringContent("slow down") },
            new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent("ok", Encoding.UTF8, "text/plain") }
        });
        using IWrappedHttpClient client = BuildClientWithRetry(handler, retries: 1);

        HttpResult<string> result = await client.GetAsync<string>("path");

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Data);
    }

    [Fact]
    public async Task NoRetryOn403()
    {
        FakeHttpMessageHandler handler = new(new[]
        {
            new HttpResponseMessage(HttpStatusCode.Forbidden)
                { Content = new StringContent("forbidden") },
            new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent("\"ok\"", Encoding.UTF8, "application/json") }
        });
        using IWrappedHttpClient client = BuildClientWithRetry(handler, retries: 2);

        HttpResult<string> result = await client.GetAsync<string>("path");

        Assert.False(result.IsSuccess);
        Assert.Equal(HttpStatusCode.Forbidden, result.StatusCode);
    }

    [Fact]
    public async Task ExponentialBackoff_CompletesWithCorrectResult()
    {
        FakeHttpMessageHandler handler = new(new[]
        {
            new HttpResponseMessage(HttpStatusCode.InternalServerError)
                { Content = new StringContent("error") },
            new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent("done", Encoding.UTF8, "text/plain") }
        });
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithRetry(count: 1, delay: TimeSpan.FromMilliseconds(1), exponentialBackoff: true)
            .WithHttpMessageHandler(handler)
            .Build();

        HttpResult<string> result = await client.GetAsync<string>("path");

        Assert.True(result.IsSuccess);
        Assert.Equal("done", result.Data);
    }

    [Fact]
    public async Task GetAsync_BadJson_ReturnsDeserializationFail()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not-valid-json", Encoding.UTF8, "application/json")
        });
        using IWrappedHttpClient client = BuildClient(handler);

        HttpResult<SampleDto> result = await client.GetAsync<SampleDto>("items/1");

        Assert.False(result.IsSuccess);
        Assert.Contains("Deserialization failed", result.ErrorMessage);
    }

    [Fact]
    public async Task Dispose_DisposesUnderlyingClient()
    {
        FakeHttpMessageHandler handler = new(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("\"ok\"", Encoding.UTF8, "application/json")
        });
        IWrappedHttpClient client = BuildClient(handler);
        client.Dispose();

        await Assert.ThrowsAnyAsync<Exception>(() => client.GetAsync<string>("path"));
    }
}
