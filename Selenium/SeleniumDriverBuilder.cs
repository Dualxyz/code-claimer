using System.Drawing;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;

namespace HttpClientWrapper.Selenium;

/// <summary>
/// Fluent builder for constructing a configured <see cref="WrappedWebDriver"/>.
/// Selenium Manager (bundled with Selenium 4.6+) automatically locates or downloads
/// the appropriate browser driver — no manual driver setup required.
/// </summary>
/// <example>
/// <code>
/// using var browser = new SeleniumDriverBuilder()
///     .WithChrome()
///     .Headless()
///     .WithWindowSize(1920, 1080)
///     .WithDefaultExplicitWait(TimeSpan.FromSeconds(10))
///     .WithDownloadDirectory(@"C:\Downloads")
///     .Build();
/// </code>
/// </example>
public sealed class SeleniumDriverBuilder
{
    private readonly SeleniumDriverOptions _options = new();

    // ── Browser ───────────────────────────────────────────────────────────────

    public SeleniumDriverBuilder WithChrome()
    {
        _options.Browser = Browser.Chrome;
        return this;
    }

    public SeleniumDriverBuilder WithFirefox()
    {
        _options.Browser = Browser.Firefox;
        return this;
    }

    public SeleniumDriverBuilder WithEdge()
    {
        _options.Browser = Browser.Edge;
        return this;
    }

    // ── Display ───────────────────────────────────────────────────────────────

    public SeleniumDriverBuilder Headless()
    {
        _options.Headless = true;
        return this;
    }

    public SeleniumDriverBuilder WithWindowSize(int width, int height)
    {
        _options.WindowSize = (width, height);
        return this;
    }

    // ── Timeouts ──────────────────────────────────────────────────────────────

    public SeleniumDriverBuilder WithImplicitWait(TimeSpan timeout)
    {
        _options.ImplicitWait = timeout;
        return this;
    }

    public SeleniumDriverBuilder WithPageLoadTimeout(TimeSpan timeout)
    {
        _options.PageLoadTimeout = timeout;
        return this;
    }

    /// <summary>
    /// Sets the timeout used by WaitForElement / WaitUntilVisible / WaitUntilClickable
    /// when no explicit timeout is passed at the call site.
    /// </summary>
    public SeleniumDriverBuilder WithDefaultExplicitWait(TimeSpan timeout)
    {
        _options.DefaultExplicitWait = timeout;
        return this;
    }

    // ── Browser options ───────────────────────────────────────────────────────

    public SeleniumDriverBuilder WithDownloadDirectory(string path)
    {
        _options.DownloadDirectory = path;
        return this;
    }

    public SeleniumDriverBuilder WithUserAgent(string userAgent)
    {
        _options.UserAgent = userAgent;
        return this;
    }

    public SeleniumDriverBuilder WithProxy(string proxyUrl)
    {
        _options.ProxyUrl = proxyUrl;
        return this;
    }

    /// <summary>Passes a raw browser argument (e.g. "--disable-extensions").</summary>
    public SeleniumDriverBuilder WithArgument(string argument)
    {
        _options.AdditionalArguments.Add(argument);
        return this;
    }

    public SeleniumDriverBuilder AcceptInsecureCertificates()
    {
        _options.AcceptInsecureCerts = true;
        return this;
    }

    /// <summary>Path to the browser binary when you want to use a non-default installation.</summary>
    public SeleniumDriverBuilder WithBinaryLocation(string path)
    {
        _options.BinaryLocation = path;
        return this;
    }

    // ── Build ─────────────────────────────────────────────────────────────────

    public WrappedWebDriver Build()
    {
        IWebDriver driver = _options.Browser switch
        {
            Browser.Chrome => BuildChrome(),
            Browser.Firefox => BuildFirefox(),
            Browser.Edge => BuildEdge(),
            _ => throw new NotSupportedException($"Browser '{_options.Browser}' is not supported.")
        };

        driver.Manage().Timeouts().ImplicitWait = _options.ImplicitWait;
        driver.Manage().Timeouts().PageLoad = _options.PageLoadTimeout;

        if (_options.WindowSize.HasValue)
        {
            (int width, int height) = _options.WindowSize.Value;
            driver.Manage().Window.Size = new Size(width, height);
        }

        return new WrappedWebDriver(driver, _options);
    }

    // ─────────────────────────────────────────────────────────────────────────

    private ChromeDriver BuildChrome()
    {
        ChromeOptions options = new ChromeOptions();

        if (_options.Headless)
        {
            options.AddArgument("--headless=new");
            options.AddArgument("--disable-gpu");
            options.AddArgument(WindowSizeArg());
        }

        if (_options.AcceptInsecureCerts)
            options.AcceptInsecureCertificates = true;

        if (_options.UserAgent is not null)
            options.AddArgument($"--user-agent={_options.UserAgent}");

        if (_options.BinaryLocation is not null)
            options.BinaryLocation = _options.BinaryLocation;

        if (_options.ProxyUrl is not null)
            options.Proxy = BuildProxy();

        if (_options.DownloadDirectory is not null)
        {
            options.AddUserProfilePreference("download.default_directory", _options.DownloadDirectory);
            options.AddUserProfilePreference("download.prompt_for_download", false);
        }

        foreach (string argument in _options.AdditionalArguments)
            options.AddArgument(argument);

        return new ChromeDriver(options);
    }

    private FirefoxDriver BuildFirefox()
    {
        FirefoxOptions opts = new FirefoxOptions();

        if (_options.Headless)
            opts.AddArgument("--headless");

        if (_options.AcceptInsecureCerts)
            opts.AcceptInsecureCertificates = true;

        if (_options.UserAgent is not null)
            opts.SetPreference("general.useragent.override", _options.UserAgent);

        if (_options.BinaryLocation is not null)
            opts.BinaryLocation = _options.BinaryLocation;

        if (_options.ProxyUrl is not null)
            opts.Proxy = BuildProxy();

        if (_options.DownloadDirectory is not null)
        {
            opts.SetPreference("browser.download.folderList", 2);
            opts.SetPreference("browser.download.dir", _options.DownloadDirectory);
            opts.SetPreference("browser.download.useDownloadDir", true);
            opts.SetPreference("browser.download.manager.showWhenStarting", false);
        }

        foreach (string arg in _options.AdditionalArguments)
            opts.AddArgument(arg);

        return new FirefoxDriver(opts);
    }

    private EdgeDriver BuildEdge()
    {
        EdgeOptions opts = new EdgeOptions();

        if (_options.Headless)
        {
            opts.AddArgument("--headless=new");
            opts.AddArgument("--disable-gpu");
            opts.AddArgument(WindowSizeArg());
        }

        if (_options.AcceptInsecureCerts)
            opts.AcceptInsecureCertificates = true;

        if (_options.UserAgent is not null)
            opts.AddArgument($"--user-agent={_options.UserAgent}");

        if (_options.BinaryLocation is not null)
            opts.BinaryLocation = _options.BinaryLocation;

        if (_options.ProxyUrl is not null)
            opts.Proxy = BuildProxy();

        if (_options.DownloadDirectory is not null)
        {
            opts.AddUserProfilePreference("download.default_directory", _options.DownloadDirectory);
            opts.AddUserProfilePreference("download.prompt_for_download", false);
        }

        foreach (string arg in _options.AdditionalArguments)
            opts.AddArgument(arg);

        return new EdgeDriver(opts);
    }

    private Proxy BuildProxy() =>
        new() { HttpProxy = _options.ProxyUrl, SslProxy = _options.ProxyUrl };

    private string WindowSizeArg()
    {
        (int width, int height) = _options.WindowSize ?? (1920, 1080);
        return $"--window-size={width},{height}";
    }
}