using HttpClientWrapper.Tests.Helpers;

namespace HttpClientWrapper.Tests.Http;

public sealed class HttpClientBuilderTests
{
    private static HttpResponseMessage OkResponse(string body = "\"ok\"") =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public void WithBaseUrl_SetsBaseAddress()
    {
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithHttpMessageHandler(new FakeHttpMessageHandler(OkResponse()))
            .Build();

        Assert.Equal("https://api.example.com/", client.BaseAddress?.ToString());
    }

    [Fact]
    public void WithBaseUrl_TrimsTrailingSlash()
    {
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com/")
            .WithHttpMessageHandler(new FakeHttpMessageHandler(OkResponse()))
            .Build();

        Assert.Equal("https://api.example.com/", client.BaseAddress?.ToString());
    }

    [Fact]
    public void WithTimeoutSeconds_SetsTimeout()
    {
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithTimeoutSeconds(42)
            .WithHttpMessageHandler(new FakeHttpMessageHandler(OkResponse()))
            .Build();

        Assert.Equal(TimeSpan.FromSeconds(42), client.Timeout);
    }

    [Fact]
    public async Task WithBearerToken_SetsAuthHeader()
    {
        FakeHttpMessageHandler handler = new(OkResponse());
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithBearerToken("my-token")
            .WithHttpMessageHandler(handler)
            .Build();

        await client.GetAsync<string>("path");

        AuthenticationHeaderValue? auth = handler.LastRequest?.Headers.Authorization;
        Assert.NotNull(auth);
        Assert.Equal("Bearer", auth.Scheme);
        Assert.Equal("my-token", auth.Parameter);
    }

    [Fact]
    public async Task WithBasicAuth_SetsAuthHeader()
    {
        FakeHttpMessageHandler handler = new(OkResponse());
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithBasicAuth("user", "pass")
            .WithHttpMessageHandler(handler)
            .Build();

        await client.GetAsync<string>("path");

        AuthenticationHeaderValue? auth = handler.LastRequest?.Headers.Authorization;
        Assert.NotNull(auth);
        Assert.Equal("Basic", auth.Scheme);
        string expected = Convert.ToBase64String(Encoding.UTF8.GetBytes("user:pass"));
        Assert.Equal(expected, auth.Parameter);
    }

    [Fact]
    public async Task WithBearerToken_ClearsBasicAuth()
    {
        FakeHttpMessageHandler handler = new(OkResponse());
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithBasicAuth("user", "pass")
            .WithBearerToken("token")
            .WithHttpMessageHandler(handler)
            .Build();

        await client.GetAsync<string>("path");

        AuthenticationHeaderValue? auth = handler.LastRequest?.Headers.Authorization;
        Assert.NotNull(auth);
        Assert.Equal("Bearer", auth.Scheme);
    }

    [Fact]
    public async Task WithBasicAuth_ClearsBearerToken()
    {
        FakeHttpMessageHandler handler = new(OkResponse());
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithBearerToken("token")
            .WithBasicAuth("user", "pass")
            .WithHttpMessageHandler(handler)
            .Build();

        await client.GetAsync<string>("path");

        AuthenticationHeaderValue? auth = handler.LastRequest?.Headers.Authorization;
        Assert.NotNull(auth);
        Assert.Equal("Basic", auth.Scheme);
    }

    [Fact]
    public async Task WithHeader_AddedToRequests()
    {
        FakeHttpMessageHandler handler = new(OkResponse());
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithHeader("X-Custom", "value123")
            .WithHttpMessageHandler(handler)
            .Build();

        await client.GetAsync<string>("path");

        Assert.True(handler.LastRequest?.Headers.Contains("X-Custom"));
        Assert.Equal("value123", handler.LastRequest?.Headers.GetValues("X-Custom").First());
    }

    [Fact]
    public async Task WithHeaders_MultipleAddedToRequests()
    {
        FakeHttpMessageHandler handler = new(OkResponse());
        Dictionary<string, string> headers = new()
        {
            ["X-One"] = "1",
            ["X-Two"] = "2"
        };
        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithHeaders(headers)
            .WithHttpMessageHandler(handler)
            .Build();

        await client.GetAsync<string>("path");

        Assert.Equal("1", handler.LastRequest?.Headers.GetValues("X-One").First());
        Assert.Equal("2", handler.LastRequest?.Headers.GetValues("X-Two").First());
    }

    [Fact]
    public async Task WithoutRedirects_DisablesFollowing()
    {
        HttpResponseMessage redirectResponse = new(HttpStatusCode.Moved);
        redirectResponse.Headers.Location = new Uri("https://api.example.com/new");
        FakeHttpMessageHandler handler = new(redirectResponse);

        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithoutRedirects()
            .WithHttpMessageHandler(handler)
            .Build();

        HttpResult<string> result = await client.GetAsync<string>("path");

        Assert.False(result.IsSuccess);
        Assert.Equal(HttpStatusCode.Moved, result.StatusCode);
    }

    [Fact]
    public async Task WithRetry_RetriesOnServerError()
    {
        FakeHttpMessageHandler handler = new(new[]
        {
            new HttpResponseMessage(HttpStatusCode.InternalServerError)
                { Content = new StringContent("error") },
            new HttpResponseMessage(HttpStatusCode.InternalServerError)
                { Content = new StringContent("error") },
            new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent("success", Encoding.UTF8, "text/plain") }
        });

        using IWrappedHttpClient client = new HttpClientBuilder()
            .WithBaseUrl("https://api.example.com")
            .WithRetry(count: 2, delay: TimeSpan.FromMilliseconds(1))
            .WithHttpMessageHandler(handler)
            .Build();

        HttpResult<string> result = await client.GetAsync<string>("path");

        Assert.True(result.IsSuccess);
        Assert.Equal("success", result.Data);
    }
}
