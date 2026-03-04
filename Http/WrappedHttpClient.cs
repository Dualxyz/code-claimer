namespace HttpClientWrapper.Http;

/// <summary>
/// A thin, strongly-typed wrapper around <see cref="HttpClient"/> produced by
/// <see cref="HttpClientBuilder"/>. Supports automatic retry with optional
/// exponential back-off on transient HTTP and network failures.
/// </summary>
public sealed class WrappedHttpClient(HttpClient client, HttpClientOptions options) : IWrappedHttpClient
{
    // Status codes considered transient and eligible for retry.
    private static readonly HashSet<HttpStatusCode> RetryableStatusCodes =
    [
        HttpStatusCode.TooManyRequests,
        HttpStatusCode.InternalServerError,
        HttpStatusCode.BadGateway,
        HttpStatusCode.ServiceUnavailable,
        HttpStatusCode.GatewayTimeout,
    ];

    // ── Properties ────────────────────────────────────────────────────────────

    public Uri? BaseAddress => client.BaseAddress;
    public TimeSpan Timeout => client.Timeout;

    // ── Public API ────────────────────────────────────────────────────────────

    public Task<HttpResult<T>> GetAsync<T>(string path, CancellationToken ct = default) =>
        SendWithRetryAsync<T>(() => client.GetAsync(Resolve(path), ct), ct);

    public Task<HttpResult<T>> PostAsync<T>(string path, object? body = null,
        CancellationToken cancellationToken = default) =>
        SendWithRetryAsync<T>(() => client.PostAsync(Resolve(path), Serialize(body), cancellationToken),
            cancellationToken);

    public Task<HttpResult<T>> PutAsync<T>(string path, object? body = null, CancellationToken ct = default) =>
        SendWithRetryAsync<T>(() => client.PutAsync(Resolve(path), Serialize(body), ct), ct);

    public Task<HttpResult<T>> PatchAsync<T>(string path, object? body = null, CancellationToken ct = default) =>
        SendWithRetryAsync<T>(() => client.PatchAsync(Resolve(path), Serialize(body), ct), ct);

    public Task<HttpResult<T>> DeleteAsync<T>(string path, CancellationToken ct = default) =>
        SendWithRetryAsync<T>(() => client.DeleteAsync(Resolve(path), ct), ct);

    /// <summary>Convenience overload that returns the raw response body as a string.</summary>
    public Task<HttpResult<string>> DeleteAsync(string path, CancellationToken ct = default) =>
        DeleteAsync<string>(path, ct);

    /// <summary>
    /// Sends a raw <see cref="HttpRequestMessage"/> and deserializes the response.
    /// Use this when you need full control over the request (e.g. multipart, custom headers).
    /// </summary>
    public async Task<HttpResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken ct = default)
    {
        try
        {
            HttpResponseMessage response = await client.SendAsync(request, ct);
            return await ParseResponseAsync<T>(response);
        }
        catch (Exception ex)
        {
            return HttpResult<T>.Fail(ex.Message);
        }
    }

    // ── Retry core ────────────────────────────────────────────────────────────

    private async Task<HttpResult<T>> SendWithRetryAsync<T>(Func<Task<HttpResponseMessage>> requestFactory,
        CancellationToken ct)
    {
        int maxAttempts = options.RetryCount + 1;
        HttpResult<T>? lastResult = null;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (attempt > 0)
            {
                TimeSpan delay = options.ExponentialBackoff
                    ? TimeSpan.FromMilliseconds(options.RetryDelay.TotalMilliseconds * attempt)
                    : options.RetryDelay;

                await Task.Delay(delay, ct);
            }

            try
            {
                HttpResponseMessage response = await requestFactory();
                lastResult = await ParseResponseAsync<T>(response);

                // Only retry on retryable status codes; anything else is final.
                if (lastResult.IsSuccess || !RetryableStatusCodes.Contains(lastResult.StatusCode))
                    return lastResult;
            }
            catch (HttpRequestException ex) when (attempt < maxAttempts - 1)
            {
                lastResult = HttpResult<T>.Fail($"Network error: {ex.Message}");
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested && attempt < maxAttempts - 1)
            {
                lastResult = HttpResult<T>.Fail($"Request timed out: {ex.Message}");
            }
        }

        return lastResult ?? HttpResult<T>.Fail("Request failed after all retry attempts.");
    }

    // ── Parsing ───────────────────────────────────────────────────────────────

    private async Task<HttpResult<T>> ParseResponseAsync<T>(HttpResponseMessage response)
    {
        IReadOnlyDictionary<string, IEnumerable<string>> headers =
            response.Headers.ToDictionary(h => h.Key, h => h.Value);

        if (!response.IsSuccessStatusCode)
        {
            string body = await response.Content.ReadAsStringAsync();
            return HttpResult<T>.Fail(
                $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}: {body}",
                response.StatusCode);
        }

        if (typeof(T) == typeof(string))
        {
            string text = await response.Content.ReadAsStringAsync();
            return HttpResult<T>.Ok((T)(object)text, response.StatusCode, headers);
        }

        try
        {
            T? data = await response.Content
                .ReadFromJsonAsync<T>(options.JsonOptions, CancellationToken.None);
            return HttpResult<T>.Ok(data!, response.StatusCode, headers);
        }
        catch (JsonException ex)
        {
            return HttpResult<T>.Fail(
                $"Deserialization failed: {ex.Message}",
                response.StatusCode);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private StringContent? Serialize(object? body)
    {
        if (body is null) return null;
        string json = JsonSerializer.Serialize(body, options.JsonOptions);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    private static string Resolve(string path) => path.TrimStart('/');

    public void Dispose() => client.Dispose();
}