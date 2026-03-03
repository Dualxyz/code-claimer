namespace HttpClientWrapper.Http;

/// <summary>
/// Represents the outcome of an HTTP request, wrapping either a deserialized
/// response body or error information.
/// </summary>
public sealed class HttpResult<T>
{
    public bool IsSuccess { get; private init; }
    public HttpStatusCode StatusCode { get; private init; }
    public T? Data { get; private init; }
    public string? ErrorMessage { get; private init; }

    public IReadOnlyDictionary<string, IEnumerable<string>> Headers { get; init; }
        = new Dictionary<string, IEnumerable<string>>();

    // ── Factories ─────────────────────────────────────────────────────────────

    public static HttpResult<T> Ok(
        T data,
        HttpStatusCode status,
        IReadOnlyDictionary<string, IEnumerable<string>> headers) =>
        new() { IsSuccess = true, StatusCode = status, Data = data, Headers = headers };

    public static HttpResult<T> Fail(
        string error,
        HttpStatusCode status = HttpStatusCode.InternalServerError) =>
        new() { IsSuccess = false, StatusCode = status, ErrorMessage = error };

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns <see cref="Data"/> if the request succeeded, or throws an
    /// <see cref="HttpRequestException"/> with the error details.
    /// </summary>
    public T Unwrap() =>
        IsSuccess && Data is not null
            ? Data
            : throw new HttpRequestException(
                $"HTTP {(int)StatusCode} – {ErrorMessage}");

    /// <summary>Returns <see cref="Data"/> or <paramref name="fallback"/> on failure.</summary>
    public T? GetValueOrDefault(T? fallback = default) => IsSuccess ? Data : fallback;

    public override string ToString() => IsSuccess
        ? $"[{(int)StatusCode}] OK"
        : $"[{(int)StatusCode}] Error: {ErrorMessage}";
}