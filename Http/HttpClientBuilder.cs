namespace HttpClientWrapper.Http;

/// <summary>Fluent builder for constructing a configured <see cref="WrappedHttpClient"/>.</summary>
public sealed class HttpClientBuilder
{
    private readonly HttpClientOptions _options = new();
    private HttpMessageHandler? _customHandler;

    // ── URL ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sets the base URL for all requests. A trailing slash is automatically trimmed.
    /// </summary>
    /// <example><code>.WithBaseUrl("https://api.example.com")</code></example>
    public HttpClientBuilder WithBaseUrl(string baseUrl)
    {
        _options.BaseUrl = baseUrl.TrimEnd('/');
        return this;
    }

    // ── Timeout ───────────────────────────────────────────────────────────────

    /// <summary>Sets the request timeout. Defaults to 100 seconds.</summary>
    /// <example>
    /// <code>.WithTimeout(TimeSpan.FromSeconds(30))</code>
    /// </example>
    public HttpClientBuilder WithTimeout(TimeSpan timeout)
    {
        _options.Timeout = timeout;
        return this;
    }

    /// <summary>Convenience overload of <see cref="WithTimeout"/> that accepts seconds.</summary>
    /// <example><code>.WithTimeoutSeconds(30)</code></example>
    public HttpClientBuilder WithTimeoutSeconds(double seconds) =>
        WithTimeout(TimeSpan.FromSeconds(seconds));

    // ── Authentication ────────────────────────────────────────────────────────

    /// <summary>
    /// Adds an <c>Authorization: Bearer &lt;token&gt;</c> header to every request.
    /// Mutually exclusive with <see cref="WithBasicAuth"/>; the last call wins.
    /// </summary>
    /// <example><code>.WithBearerToken("my-secret-token")</code></example>
    public HttpClientBuilder WithBearerToken(string token)
    {
        _options.BearerToken = token;
        _options.BasicAuth = null; // mutually exclusive
        return this;
    }

    /// <summary>
    /// Adds an <c>Authorization: Basic &lt;base64&gt;</c> header to every request.
    /// Mutually exclusive with <see cref="WithBearerToken"/>; the last call wins.
    /// </summary>
    /// <example><code>.WithBasicAuth("user", "pass")</code></example>
    public HttpClientBuilder WithBasicAuth(string username, string password)
    {
        _options.BasicAuth = (username, password);
        _options.BearerToken = null; // mutually exclusive
        return this;
    }

    // ── Headers ───────────────────────────────────────────────────────────────

    /// <summary>Adds a single default header sent with every request.</summary>
    /// <example><code>.WithHeader("X-App-Version", "1.0")</code></example>
    public HttpClientBuilder WithHeader(string name, string value)
    {
        _options.DefaultHeaders[name] = value;
        return this;
    }

    /// <summary>
    /// Adds multiple default headers sent with every request.
    /// Duplicate names overwrite earlier values.
    /// </summary>
    /// <example><code>.WithHeaders(new Dictionary&lt;string, string&gt; { ["Accept-Language"] = "en-US" })</code></example>
    public HttpClientBuilder WithHeaders(IEnumerable<KeyValuePair<string, string>> headers)
    {
        foreach ((string k, string v) in headers) _options.DefaultHeaders[k] = v;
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
        _options.RetryCount = count;
        _options.ExponentialBackoff = exponentialBackoff;

        if (delay.HasValue) _options.RetryDelay = delay.Value;
        return this;
    }

    // ── Serialization ─────────────────────────────────────────────────────────

    /// <summary>
    /// Overrides the <see cref="JsonSerializerOptions"/> used for serializing request bodies
    /// and deserializing responses. Defaults to <see cref="JsonSerializerOptions.Web"/>.
    /// </summary>
    /// <example><code>.WithJsonOptions(new JsonSerializerOptions { PropertyNameCaseInsensitive = true })</code></example>
    public HttpClientBuilder WithJsonOptions(JsonSerializerOptions jsonOptions)
    {
        _options.JsonOptions = jsonOptions;
        return this;
    }

    // ── Redirects ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Disables automatic following of HTTP 3xx redirects.
    /// By default, redirects are followed.
    /// </summary>
    /// <example><code>.WithoutRedirects()</code></example>
    public HttpClientBuilder WithoutRedirects()
    {
        _options.FollowRedirects = false;
        return this;
    }

    // ── Custom handler (useful for testing / DelegatingHandler chains) ─────────

    /// <summary>
    /// Replaces the default <see cref="HttpClientHandler"/> with a custom one.
    /// Useful for injecting fakes in tests or inserting <see cref="DelegatingHandler"/> pipelines.
    /// </summary>
    /// <example><code>.WithHttpMessageHandler(new FakeHttpMessageHandler())</code></example>
    public HttpClientBuilder WithHttpMessageHandler(HttpMessageHandler handler)
    {
        _customHandler = handler;
        return this;
    }

    // ── Build ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds and returns a configured <see cref="IWrappedHttpClient"/>.
    /// The caller is responsible for disposing the returned instance.
    /// </summary>
    public IWrappedHttpClient Build()
    {
        HttpMessageHandler baseHandler = _customHandler ?? new HttpClientHandler
        {
            AllowAutoRedirect = _options.FollowRedirects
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