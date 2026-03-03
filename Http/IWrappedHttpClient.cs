namespace HttpClientWrapper.Http;

/// <summary>
/// Abstraction over <see cref="WrappedHttpClient"/> for use in dependency
/// injection and unit-testing scenarios.
/// </summary>
public interface IWrappedHttpClient : IDisposable
{
    Uri? BaseAddress { get; }
    TimeSpan Timeout { get; }

    Task<HttpResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default);
    Task<HttpResult<T>> PostAsync<T>(string path, object? body = null, CancellationToken cancellationToken = default);
    Task<HttpResult<T>> PutAsync<T>(string path, object? body = null, CancellationToken cancellationToken = default);
    Task<HttpResult<T>> PatchAsync<T>(string path, object? body = null, CancellationToken cancellationToken = default);
    Task<HttpResult<T>> DeleteAsync<T>(string path, CancellationToken cancellationToken = default);
    Task<HttpResult<string>> DeleteAsync(string path, CancellationToken cancellationToken = default);
    Task<HttpResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken = default);
}
