using OpenQA.Selenium.Support.UI;
using Cookie = OpenQA.Selenium.Cookie;

namespace HttpClientWrapper.Tests.Selenium;

public sealed class WrappedWebDriverTests
{
    private readonly Mock<IWebDriver> _driverMock;
    private readonly Mock<INavigation> _navigationMock;
    private readonly Mock<IOptions> _optionsMock;
    private readonly Mock<ICookieJar> _cookieJarMock;
    private readonly Mock<IWebElement> _elementMock;
    private readonly SeleniumDriverOptions _options;
    private readonly WrappedWebDriver _sut;

    public WrappedWebDriverTests()
    {
        _driverMock = new Mock<IWebDriver>();
        _navigationMock = new Mock<INavigation>();
        _optionsMock = new Mock<IOptions>();
        _cookieJarMock = new Mock<ICookieJar>();
        _elementMock = new Mock<IWebElement>();

        _driverMock.Setup(d => d.Navigate()).Returns(_navigationMock.Object);
        _driverMock.Setup(d => d.Manage()).Returns(_optionsMock.Object);
        _optionsMock.Setup(o => o.Cookies).Returns(_cookieJarMock.Object);

        _options = new SeleniumDriverOptions
        {
            DefaultExplicitWait = TimeSpan.FromMilliseconds(500)
        };

        _sut = new WrappedWebDriver(_driverMock.Object, _options);
    }

    [Fact]
    public void NavigateTo_CallsGoToUrl_ReturnsUrl()
    {
        _driverMock.Setup(d => d.Url).Returns("https://example.com");

        SeleniumResult<string> result = _sut.NavigateTo("https://example.com");

        _navigationMock.Verify(n => n.GoToUrl("https://example.com"), Times.Once);
        Assert.True(result.IsSuccess);
        Assert.Equal("https://example.com", result.Data);
    }

    [Fact]
    public void NavigateTo_WhenThrows_ReturnsFail()
    {
        _navigationMock
            .Setup(n => n.GoToUrl(It.IsAny<string>()))
            .Throws(new WebDriverException("connection refused"));

        SeleniumResult<string> result = _sut.NavigateTo("https://example.com");

        Assert.False(result.IsSuccess);
        Assert.Contains("WebDriver error", result.ErrorMessage);
    }

    [Fact]
    public void FindElement_ReturnsElement()
    {
        By by = By.Id("myId");
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<IWebElement> result = _sut.FindElement(by);

        Assert.True(result.IsSuccess);
        Assert.Same(_elementMock.Object, result.Data);
    }

    [Fact]
    public void FindElement_WhenNotFound_ReturnsFail()
    {
        By by = By.Id("missing");
        _driverMock.Setup(d => d.FindElement(by)).Throws(new NoSuchElementException("not found"));

        SeleniumResult<IWebElement> result = _sut.FindElement(by);

        Assert.False(result.IsSuccess);
        Assert.Contains("Element not found", result.ErrorMessage);
    }

    [Fact]
    public void FindElements_ReturnsCollection()
    {
        By by = By.CssSelector(".item");
        IReadOnlyCollection<IWebElement> collection = new List<IWebElement> { _elementMock.Object };
        _driverMock.Setup(d => d.FindElements(by)).Returns(new ReadOnlyCollectionWrapper(collection));

        SeleniumResult<IReadOnlyCollection<IWebElement>> result = _sut.FindElements(by);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Data!);
    }

    [Fact]
    public void Click_CallsElementClick()
    {
        By by = By.Id("btn");
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<bool> result = _sut.Click(by);

        _elementMock.Verify(e => e.Click(), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Type_ClearsThenSendsKeys()
    {
        By by = By.Id("input");
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<bool> result = _sut.Type(by, "hello");

        _elementMock.Verify(e => e.Clear(), Times.Once);
        _elementMock.Verify(e => e.SendKeys("hello"), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void GetText_ReturnsElementText()
    {
        By by = By.Id("label");
        _elementMock.Setup(e => e.Text).Returns("sample text");
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<string> result = _sut.GetText(by);

        Assert.True(result.IsSuccess);
        Assert.Equal("sample text", result.Data);
    }

    [Fact]
    public void GetAttribute_ReturnsValue()
    {
        By by = By.Id("link");
        _elementMock.Setup(e => e.GetDomAttribute("href")).Returns("https://example.com");
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<string?> result = _sut.GetAttribute(by, "href");

        Assert.True(result.IsSuccess);
        Assert.Equal("https://example.com", result.Data);
    }

    [Fact]
    public void IsDisplayed_ReturnsElementDisplayed()
    {
        By by = By.Id("el");
        _elementMock.Setup(e => e.Displayed).Returns(true);
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<bool> result = _sut.IsDisplayed(by);

        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
    }

    [Fact]
    public void IsEnabled_ReturnsElementEnabled()
    {
        By by = By.Id("el");
        _elementMock.Setup(e => e.Enabled).Returns(false);
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<bool> result = _sut.IsEnabled(by);

        Assert.True(result.IsSuccess);
        Assert.False(result.Data);
    }

    [Fact]
    public void WaitForElement_Found_ReturnsSuccess()
    {
        By by = By.Id("el");
        _driverMock.Setup(d => d.FindElement(by)).Returns(_elementMock.Object);

        SeleniumResult<IWebElement> result = _sut.WaitForElement(by);

        Assert.True(result.IsSuccess);
        Assert.Same(_elementMock.Object, result.Data);
    }

    [Fact]
    public void WaitForElement_NotFound_ReturnsFail()
    {
        By by = By.Id("missing");
        _driverMock.Setup(d => d.FindElement(by)).Throws(new NoSuchElementException("not found"));

        SeleniumResult<IWebElement> result = _sut.WaitForElement(by, TimeSpan.FromMilliseconds(50));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void WaitUntilGone_ElementGone_ReturnsTrue()
    {
        By by = By.Id("el");
        _driverMock.Setup(d => d.FindElement(by)).Throws(new NoSuchElementException("gone"));

        SeleniumResult<bool> result = _sut.WaitUntilGone(by, TimeSpan.FromMilliseconds(200));

        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
    }

    [Fact]
    public void ExecuteScript_ReturnsResult()
    {
        Mock<IWebDriver> jsMock = new Mock<IWebDriver>().As<IJavaScriptExecutor>()
            .Object as Mock<IWebDriver> ?? _driverMock;

        // Use a driver that implements IJavaScriptExecutor
        Mock<IJsDriver> jsDriverMock = new();
        jsDriverMock.Setup(d => d.Navigate()).Returns(_navigationMock.Object);
        jsDriverMock.Setup(d => d.Manage()).Returns(_optionsMock.Object);
        jsDriverMock.Setup(d => d.ExecuteScript(It.IsAny<string>(), It.IsAny<object[]>()))
            .Returns("script-result");

        using WrappedWebDriver driver = new(jsDriverMock.Object, _options);
        SeleniumResult<object?> result = driver.ExecuteScript("return 'script-result';");

        Assert.True(result.IsSuccess);
        Assert.Equal("script-result", result.Data);
    }

    [Fact]
    public void AddCookie_CallsAddCookie()
    {
        SeleniumResult<bool> result = _sut.AddCookie("session", "abc123");

        _cookieJarMock.Verify(c => c.AddCookie(It.Is<Cookie>(
            cookie => cookie.Name == "session" && cookie.Value == "abc123")), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void GetCookie_ReturnsCookie()
    {
        Cookie seleniumCookie = new("token", "xyz");
        _cookieJarMock.Setup(c => c.GetCookieNamed("token")).Returns(seleniumCookie);

        SeleniumResult<Cookie?> result = _sut.GetCookie("token");

        Assert.True(result.IsSuccess);
        Assert.Equal("xyz", result.Data?.Value);
    }

    [Fact]
    public void DeleteCookie_CallsDeleteCookieNamed()
    {
        SeleniumResult<bool> result = _sut.DeleteCookie("session");

        _cookieJarMock.Verify(c => c.DeleteCookieNamed("session"), Times.Once);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Dispose_CallsQuit()
    {
        _sut.Dispose();
        _driverMock.Verify(d => d.Quit(), Times.Once);
    }

    [Fact]
    public void Dispose_DoesNotThrow_WhenQuitThrows()
    {
        _driverMock.Setup(d => d.Quit()).Throws(new WebDriverException("already closed"));
        Exception? ex = Record.Exception(() => _sut.Dispose());
        Assert.Null(ex);
    }

    // Helper interface combining IWebDriver + IJavaScriptExecutor for mock setup
    public interface IJsDriver : IWebDriver, IJavaScriptExecutor { }

    // Helper to adapt IReadOnlyCollection<IWebElement> to ReadOnlyCollection<IWebElement>
    private sealed class ReadOnlyCollectionWrapper : System.Collections.ObjectModel.ReadOnlyCollection<IWebElement>
    {
        public ReadOnlyCollectionWrapper(IReadOnlyCollection<IWebElement> source)
            : base(new List<IWebElement>(source)) { }
    }
}
