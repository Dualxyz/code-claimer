using OpenQA.Selenium.Support.UI;
using Cookie = OpenQA.Selenium.Cookie;

namespace HttpClientWrapper.Selenium;

/// <summary>
/// A strongly-typed, exception-safe wrapper around <see cref="IWebDriver"/> produced
/// by <see cref="SeleniumDriverBuilder"/>. Every method returns a <see cref="SeleniumResult{T}"/>
/// instead of throwing, keeping call-site code clean and consistent with
/// the <c>WrappedHttpClient</c> pattern.
/// </summary>
public sealed class WrappedWebDriver(IWebDriver driver, SeleniumDriverOptions options) : IDisposable
{
    // ── Properties ────────────────────────────────────────────────────────────

    public string CurrentUrl => driver.Url;
    public string Title => driver.Title;
    public string PageSource => driver.PageSource;
    public string WindowHandle => driver.CurrentWindowHandle;

    public IReadOnlyCollection<string> WindowHandles => driver.WindowHandles;

    /// <summary>Escape hatch to the underlying <see cref="IWebDriver"/> for advanced scenarios.</summary>
    public IWebDriver Driver => driver;

    // ── Navigation ────────────────────────────────────────────────────────────

    /// <summary>Navigates to <paramref name="url"/> and returns the final URL after any redirects.</summary>
    public SeleniumResult<string> NavigateTo(string url) => Try(() =>
    {
        driver.Navigate().GoToUrl(url);
        return driver.Url;
    });

    public SeleniumResult<bool> GoBack() => TryVoid(() => driver.Navigate().Back());
    public SeleniumResult<bool> GoForward() => TryVoid(() => driver.Navigate().Forward());
    public SeleniumResult<bool> Refresh() => TryVoid(() => driver.Navigate().Refresh());

    // ── Finding ───────────────────────────────────────────────────────────────

    public SeleniumResult<IWebElement> FindElement(By by) =>
        Try(() => driver.FindElement(by));

    public SeleniumResult<IReadOnlyCollection<IWebElement>> FindElements(By by) =>
        Try(() => (IReadOnlyCollection<IWebElement>)driver.FindElements(by));

    // ── Interactions ──────────────────────────────────────────────────────────

    public SeleniumResult<bool> Click(By by) =>
        TryVoid(() => driver.FindElement(by).Click());

    /// <summary>Clears then types into the element.</summary>
    public SeleniumResult<bool> Type(By by, string text) => TryVoid(() =>
    {
        IWebElement? el = driver.FindElement(by);
        el.Clear();
        el.SendKeys(text);
    });

    /// <summary>Sends raw key strokes without clearing first (useful for keyboard shortcuts).</summary>
    public SeleniumResult<bool> SendKeys(By by, string keys) =>
        TryVoid(() => driver.FindElement(by).SendKeys(keys));

    public SeleniumResult<bool> Clear(By by) =>
        TryVoid(() => driver.FindElement(by).Clear());

    public SeleniumResult<bool> Submit(By by) =>
        TryVoid(() => driver.FindElement(by).Submit());

    public SeleniumResult<string> GetText(By by) =>
        Try(() => driver.FindElement(by).Text);

    public SeleniumResult<string?> GetAttribute(By by, string attribute) =>
        Try<string?>(() => driver.FindElement(by).GetDomAttribute(attribute));

    public SeleniumResult<string> GetCssValue(By by, string property) =>
        Try(() => driver.FindElement(by).GetCssValue(property));

    public SeleniumResult<bool> IsDisplayed(By by) =>
        Try(() => driver.FindElement(by).Displayed);

    public SeleniumResult<bool> IsEnabled(By by) =>
        Try(() => driver.FindElement(by).Enabled);

    // ── Select / Dropdown ─────────────────────────────────────────────────────

    public SeleniumResult<bool> SelectByText(By by, string text) =>
        TryVoid(() => new SelectElement(driver.FindElement(by)).SelectByText(text));

    public SeleniumResult<bool> SelectByValue(By by, string value) =>
        TryVoid(() => new SelectElement(driver.FindElement(by)).SelectByValue(value));

    public SeleniumResult<bool> SelectByIndex(By by, int index) =>
        TryVoid(() => new SelectElement(driver.FindElement(by)).SelectByIndex(index));

    // ── Explicit Waits ────────────────────────────────────────────────────────

    /// <summary>Waits until the element exists in the DOM (not necessarily visible).</summary>
    public SeleniumResult<IWebElement> WaitForElement(By by, TimeSpan? timeout = null) =>
        Try(() => MakeWait(timeout).Until(d => d.FindElement(by)));

    /// <summary>Waits until the element is present AND visible.</summary>
    public SeleniumResult<IWebElement> WaitUntilVisible(By by, TimeSpan? timeout = null) =>
        Try(() => MakeWait(timeout).Until(d =>
        {
            IWebElement el = d.FindElement(by);
            return el.Displayed ? el : null;
        })!);

    /// <summary>Waits until the element is visible AND enabled (ready to click).</summary>
    public SeleniumResult<IWebElement> WaitUntilClickable(By by, TimeSpan? timeout = null) =>
        Try(() => MakeWait(timeout).Until(d =>
        {
            IWebElement el = d.FindElement(by);
            return (el.Displayed && el.Enabled) ? el : null;
        })!);

    /// <summary>Waits until the element is no longer present in the DOM.</summary>
    public SeleniumResult<bool> WaitUntilGone(By by, TimeSpan? timeout = null) =>
        Try(() => MakeWait(timeout).Until(d =>
        {
            try
            {
                d.FindElement(by);
                return false;
            }
            catch (NoSuchElementException)
            {
                return true;
            }
        }));

    public SeleniumResult<bool> WaitUntilUrlContains(string fragment, TimeSpan? timeout = null) =>
        Try(() => MakeWait(timeout).Until(d => d.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase)));

    public SeleniumResult<bool> WaitUntilTitleContains(string fragment, TimeSpan? timeout = null) =>
        Try(() => MakeWait(timeout).Until(d => d.Title.Contains(fragment, StringComparison.OrdinalIgnoreCase)));

    // ── JavaScript ────────────────────────────────────────────────────────────

    public SeleniumResult<object?> ExecuteScript(string script, params object[] args) =>
        Try<object?>(() => Js.ExecuteScript(script, args));

    public SeleniumResult<bool> ScrollIntoView(By by) =>
        TryVoid(() => Js.ExecuteScript(
            "arguments[0].scrollIntoView({behavior:'smooth',block:'center'});",
            driver.FindElement(by)));

    public SeleniumResult<bool> ScrollTo(int x, int y) =>
        TryVoid(() => Js.ExecuteScript($"window.scrollTo({x},{y});"));

    public SeleniumResult<bool> ScrollToBottom() =>
        TryVoid(() => Js.ExecuteScript("window.scrollTo(0,document.body.scrollHeight);"));

    // ── Screenshots ───────────────────────────────────────────────────────────

    /// <summary>Saves a full-page screenshot to <paramref name="filePath"/> and returns the path.</summary>
    public SeleniumResult<string> TakeScreenshot(string filePath) => Try(() =>
    {
        ((ITakesScreenshot)driver).GetScreenshot().SaveAsFile(filePath);
        return filePath;
    });

    public SeleniumResult<byte[]> TakeScreenshotBytes() =>
        Try(() => ((ITakesScreenshot)driver).GetScreenshot().AsByteArray);

    // ── Frames ────────────────────────────────────────────────────────────────

    public SeleniumResult<bool> SwitchToFrame(By by) =>
        TryVoid(() => driver.SwitchTo().Frame(driver.FindElement(by)));

    public SeleniumResult<bool> SwitchToFrame(int index) =>
        TryVoid(() => driver.SwitchTo().Frame(index));

    public SeleniumResult<bool> SwitchToFrame(string nameOrId) =>
        TryVoid(() => driver.SwitchTo().Frame(nameOrId));

    public SeleniumResult<bool> SwitchToDefaultContent() =>
        TryVoid(() => driver.SwitchTo().DefaultContent());

    // ── Windows / Tabs ────────────────────────────────────────────────────────

    public SeleniumResult<bool> SwitchToWindow(string handle) =>
        TryVoid(() => driver.SwitchTo().Window(handle));

    /// <summary>Opens a blank tab, switches to it, and returns its window handle.</summary>
    public SeleniumResult<string> OpenNewTab() => Try(() =>
    {
        Js.ExecuteScript("window.open();");
        string handle = driver.WindowHandles.Last();
        driver.SwitchTo().Window(handle);
        return handle;
    });

    public SeleniumResult<bool> CloseCurrentTab() => TryVoid(() =>
    {
        driver.Close();
        if (driver.WindowHandles.Count > 0)
            driver.SwitchTo().Window(driver.WindowHandles.Last());
    });

    // ── Cookies ───────────────────────────────────────────────────────────────

    public SeleniumResult<bool> AddCookie(string name, string value) =>
        TryVoid(() => driver.Manage().Cookies.AddCookie(new Cookie(name, value)));

    public SeleniumResult<Cookie?> GetCookie(string name) =>
        Try<Cookie?>(() => driver.Manage().Cookies.GetCookieNamed(name));

    public SeleniumResult<bool> DeleteCookie(string name) =>
        TryVoid(() => driver.Manage().Cookies.DeleteCookieNamed(name));

    public SeleniumResult<bool> DeleteAllCookies() =>
        TryVoid(() => driver.Manage().Cookies.DeleteAllCookies());

    // ── Alerts ────────────────────────────────────────────────────────────────

    public SeleniumResult<string> GetAlertText() => Try(() => driver.SwitchTo().Alert().Text);
    public SeleniumResult<bool> AcceptAlert() => TryVoid(() => driver.SwitchTo().Alert().Accept());
    public SeleniumResult<bool> DismissAlert() => TryVoid(() => driver.SwitchTo().Alert().Dismiss());

    // ── Dispose ───────────────────────────────────────────────────────────────

    public void Dispose()
    {
        try
        {
            driver.Quit();
        }
        catch
        {
            /* browser may already be closed */
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private IJavaScriptExecutor Js => (IJavaScriptExecutor)driver;

    private WebDriverWait MakeWait(TimeSpan? timeout) =>
        new(driver, timeout ?? options.DefaultExplicitWait);

    private static SeleniumResult<T> Try<T>(Func<T> action)
    {
        try
        {
            return SeleniumResult<T>.Ok(action());
        }
        catch (NoSuchElementException ex)
        {
            return SeleniumResult<T>.Fail($"Element not found: {ex.Message}", ex);
        }
        catch (ElementNotInteractableException ex)
        {
            return SeleniumResult<T>.Fail($"Element not interactable: {ex.Message}", ex);
        }
        catch (StaleElementReferenceException ex)
        {
            return SeleniumResult<T>.Fail($"Stale element reference: {ex.Message}", ex);
        }
        catch (WebDriverTimeoutException ex)
        {
            return SeleniumResult<T>.Fail($"Wait timed out: {ex.Message}", ex);
        }
        catch (WebDriverException ex)
        {
            return SeleniumResult<T>.Fail($"WebDriver error: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            return SeleniumResult<T>.Fail($"Unexpected error: {ex.Message}", ex);
        }
    }

    // Void operations reuse the same try/catch by returning true on success.
    private static SeleniumResult<bool> TryVoid(Action action) =>
        Try<bool>(() =>
        {
            action();
            return true;
        });
}