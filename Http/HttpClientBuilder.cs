namespace HttpClientWrapper.Http;

/// <summary>
/// Fluent builder for constructing a configured <see cref="WrappedHttpClient"/>.
/// </summary>
/// <example>
/// <code>
/// WrappedHttpClient client = new HttpClientBuilder()
///     .WithBaseUrl("https://api.example.com")
///     .WithTimeout(TimeSpan.FromSeconds(30))
///     .WithBearerToken("my-token")
///     .WithHeader("X-App-Version", "1.0")
///     .WithRetry(3, TimeSpan.FromMilliseconds(500), exponentialBackoff: true)
///     .Build();
/// </code>
/// </example>
public sealed class HttpClientBuilder
{
    private readonly HttpClientOptions _options = new();
    private HttpMessageHandler?        _customHandler;

    // ── URL ───────────────────────────────────────────────────────────────────

    /// <summary>Sets the base URL for all requests. A trailing slash is trimmed.</summary>
    public HttpClientBuilder WithBaseUrl(string baseUrl)
    {
        _options.BaseUrl = baseUrl.TrimEnd('/');
        return this;
    }

    // ── Timeout ───────────────────────────────────────────────────────────────

    public HttpClientBuilder WithTimeout(TimeSpan timeout)
    {
        _options.Timeout = timeout;
        return this;
    }

    public HttpClientBuilder WithTimeoutSeconds(double seconds) =>
        WithTimeout(TimeSpan.FromSeconds(seconds));

    // ── Authentication ────────────────────────────────────────────────────────

    /// <summary>Adds an <c>Authorization: Bearer &lt;token&gt;</c> header.</summary>
    public HttpClientBuilder WithBearerToken(string token)
    {
        _options.BearerToken = token;
        _options.BasicAuth   = null; // mutually exclusive
        return this;
    }

    /// <summary>Adds an <c>Authorization: Basic &lt;encoded&gt;</c> header.</summary>
    public HttpClientBuilder WithBasicAuth(string username, string password)
    {
        _options.BasicAuth   = (username, password);
        _options.BearerToken = null; // mutually exclusive
        return this;
    }

    // ── Headers ───────────────────────────────────────────────────────────────

    public HttpClientBuilder WithHeader(string name, string value)
    {
        _options.DefaultHeaders[name] = value;
        return this;
    }

    public HttpClientBuilder WithHeaders(IEnumerable<KeyValuePair<string, string>> headers)
    {
        foreach ((string k, string v) in headers)
            _options.DefaultHeaders[k] = v;
        return this;
    }

    // ── Retry ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Enables automatic retry on transient failures (5xx, 429, network errors).
    /// </summary>
    /// <param name="count">Number of retries after the initial attempt.</param>
    /// <param name="delay">Base delay between attempts. Defaults to 1 second.</param>
    /// <param name="exponentialBackoff">
    ///   When <c>true</c>, multiplies the delay by the attempt number (linear growth).
    ///   When <c>false</c>, uses a fixed delay between every attempt.
    /// </param>
    public HttpClientBuilder WithRetry(int count, TimeSpan? delay = null, bool exponentialBackoff = false)
    {
        _options.RetryCount         = count;
        _options.ExponentialBackoff = exponentialBackoff;
        if (delay.HasValue)
            _options.RetryDelay = delay.Value;
        return this;
    }

    // ── Serialization ─────────────────────────────────────────────────────────

    public HttpClientBuilder WithJsonOptions(JsonSerializerOptions jsonOptions)
    {
        _options.JsonOptions = jsonOptions;
        return this;
    }

    // ── Redirects ─────────────────────────────────────────────────────────────

    public HttpClientBuilder WithoutRedirects()
    {
        _options.FollowRedirects = false;
        return this;
    }

    // ── Custom handler (useful for testing / DelegatingHandler chains) ─────────

    public HttpClientBuilder WithHttpMessageHandler(HttpMessageHandler handler)
    {
        _customHandler = handler;
        return this;
    }

    // ── Build ─────────────────────────────────────────────────────────────────

    public IWrappedHttpClient Build()
    {
        HttpMessageHandler baseHandler = _customHandler ?? new HttpClientHandler
        {
            AllowAutoRedirect = _options.FollowRedirects,
        };

        HttpClient httpClient = new HttpClient(baseHandler)
        {
            Timeout = _options.Timeout,
        };

        if (_options.BaseUrl is not null)
            httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + '/');

        ApplyAuth(httpClient);
        ApplyHeaders(httpClient);

        return new WrappedHttpClient(httpClient, _options);
    }

    // ─────────────────────────────────────────────────────────────────────────

    private void ApplyAuth(HttpClient httpClient)
    {
        if (_options.BearerToken is not null)
        {
            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _options.BearerToken);
        }
        else if (_options.BasicAuth.HasValue)
        {
            (string username, string password) = _options.BasicAuth.Value;
            string encoded = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{username}:{password}"));
            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", encoded);
        }
    }

    private void ApplyHeaders(HttpClient httpClient)
    {
        foreach ((string name, string value) in _options.DefaultHeaders)
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation(name, value);
    }
}
