using Cookie = System.Net.Cookie;

namespace HttpClientWrapper.Http;

/// <summary>
/// Holds all configuration for the wrapped HttpClient instance.
/// Populated by <see cref="HttpClientBuilder"/> and consumed by <see cref="WrappedHttpClient"/>.
/// </summary>
public sealed class HttpClientOptions
{
    public string? BaseUrl { get; set; }
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);
    public Dictionary<string, string> DefaultHeaders { get; } = [];
    public string? BearerToken { get; set; }
    public (string Username, string Password)? BasicAuth { get; set; }
    public int RetryCount { get; set; } = 0;
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1);
    public bool ExponentialBackoff { get; set; } = false;
    public JsonSerializerOptions JsonOptions { get; set; } = JsonSerializerOptions.Web;
    public bool FollowRedirects    { get; set; } = true;
    public List<Cookie> Cookies    { get; }      = [];
}
