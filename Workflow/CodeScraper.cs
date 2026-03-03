using System.Text.RegularExpressions;
using HttpClientWrapper.Selenium;

namespace HttpClientWrapper.Workflow;

public static class CodeScraper
{
    public static List<string> Scrape(ScrapeConfig config)
    {
        using WrappedWebDriver browser = new SeleniumDriverBuilder()
            .WithChrome()
            .Headless()
            .WithWindowSize(1920, 1080)
            .WithDefaultExplicitWait(TimeSpan.FromSeconds(10))
            .Build();

        SeleniumResult<string> navResult = browser.NavigateTo(config.Url);
        if (!navResult.IsSuccess)
        {
            Console.WriteLine($"  [Scraper] Navigation failed: {navResult.ErrorMessage}");
            return [];
        }

        SeleniumResult<IReadOnlyCollection<IWebElement>> elementsResult =
            browser.FindElements(By.CssSelector(config.Selector));

        if (!elementsResult.IsSuccess)
        {
            Console.WriteLine($"  [Scraper] FindElements failed: {elementsResult.ErrorMessage}");
            return [];
        }

        List<string> codes = [];
        foreach (IWebElement element in elementsResult.Data!)
        {
            string text = element.Text.Trim();
            if (string.IsNullOrEmpty(text))
                continue;

            if (config.Pattern is not null)
            {
                Match match = Regex.Match(text, config.Pattern);
                if (match.Success)
                    codes.Add(match.Value);
            }
            else
            {
                codes.Add(text);
            }
        }

        return codes.Distinct().ToList();
    }
}
