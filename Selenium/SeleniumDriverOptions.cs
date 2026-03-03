namespace HttpClientWrapper.Selenium;

public enum Browser
{
    Chrome,
    Firefox,
    Edge
}

/// <summary>
/// Holds all configuration for the wrapped WebDriver instance.
/// Populated by <see cref="SeleniumDriverBuilder"/> and consumed by <see cref="WrappedWebDriver"/>.
/// </summary>
public sealed class SeleniumDriverOptions
{
    public Browser Browser { get; set; } = Browser.Chrome;
    public bool Headless { get; set; }
    public (int Width, int Height)? WindowSize { get; set; }
    public TimeSpan ImplicitWait { get; set; } = TimeSpan.Zero;
    public TimeSpan PageLoadTimeout { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan DefaultExplicitWait { get; set; } = TimeSpan.FromSeconds(10);
    public string? DownloadDirectory { get; set; }
    public string? UserAgent { get; set; }
    public string? ProxyUrl { get; set; }
    public List<string> AdditionalArguments { get; } = [];
    public bool AcceptInsecureCerts { get; set; }
    public string? BinaryLocation { get; set; }
}