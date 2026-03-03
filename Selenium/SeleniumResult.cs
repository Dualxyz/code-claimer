namespace HttpClientWrapper.Selenium;

/// <summary>
/// Represents the outcome of a Selenium operation, wrapping either a result value
/// or error information — mirrors the <c>HttpResult&lt;T&gt;</c> contract.
/// </summary>
public sealed class SeleniumResult<T>
{
    public bool IsSuccess { get; init; }
    public T? Data { get; init; }
    public string? ErrorMessage { get; init; }
    public Exception? Exception { get; init; }

    // ── Factories ─────────────────────────────────────────────────────────────

    public static SeleniumResult<T> Ok(T data) =>
        new() { IsSuccess = true, Data = data };

    public static SeleniumResult<T> Fail(string error, Exception? ex = null) =>
        new() { IsSuccess = false, ErrorMessage = error, Exception = ex };

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns <see cref="Data"/> if the operation succeeded, or throws an
    /// <see cref="InvalidOperationException"/> with the error details.
    /// </summary>
    public T Unwrap() =>
        IsSuccess && Data is not null
            ? Data
            : throw new InvalidOperationException(ErrorMessage ?? "Selenium operation failed.");

    /// <summary>Returns <see cref="Data"/> or <paramref name="fallback"/> on failure.</summary>
    public T? GetValueOrDefault(T? fallback = default) => IsSuccess ? Data : fallback;

    public override string ToString() =>
        IsSuccess ? $"[OK] {Data}" : $"[FAIL] {ErrorMessage}";
}