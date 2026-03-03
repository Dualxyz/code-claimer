// ── Demo ──────────────────────────────────────────────────────────────────────
// Models are in Models.cs (Post, NewPost)

using HttpClientWrapper.Http;
using Cookie = OpenQA.Selenium.Cookie;

Console.WriteLine("=== HttpClientWrapper Demo ===\n");

using IWrappedHttpClient api = new HttpClientBuilder()
    .WithBaseUrl("https://jsonplaceholder.typicode.com")
    .WithTimeoutSeconds(15)
    .WithHeader("X-App-Name", "HttpClientWrapper")
    .WithHeader("Accept", "application/json")
    .WithRetry(count: 2, delay: TimeSpan.FromMilliseconds(300), exponentialBackoff: true)
    .Build();

// ── GET ───────────────────────────────────────────────────────────────────────
Console.WriteLine("── GET /posts/1 ──");
HttpResult<Post> getResult = await api.GetAsync<Post>("posts/1");

if (getResult.IsSuccess)
    Console.WriteLine($"  Title : {getResult.Data!.Title}");
else
    Console.WriteLine($"  Error : {getResult.ErrorMessage}");

// ── GET collection ────────────────────────────────────────────────────────────
Console.WriteLine("\n── GET /posts (first 3) ──");
HttpResult<List<Post>> listResult = await api.GetAsync<List<Post>>("posts");

if (listResult.IsSuccess)
{
    foreach (Post post in listResult.Data!.Take(3))
        Console.WriteLine($"  [{post.Id}] {post.Title[..Math.Min(50, post.Title.Length)]}…");
}

// ── POST ──────────────────────────────────────────────────────────────────────
Console.WriteLine("\n── POST /posts ──");
NewPost newPost          = new NewPost(UserId: 42, Title: "Hello from builder", Body: "Builder pattern rocks.");
HttpResult<Post> postResult = await api.PostAsync<Post>("posts", newPost);

if (postResult.IsSuccess)
    Console.WriteLine($"  Created ID : {postResult.Data!.Id}");
else
    Console.WriteLine($"  Error      : {postResult.ErrorMessage}");

// ── PUT ───────────────────────────────────────────────────────────────────────
Console.WriteLine("\n── PUT /posts/1 ──");
NewPost updated         = new NewPost(UserId: 1, Title: "Updated title", Body: "Updated body.");
HttpResult<Post> putResult = await api.PutAsync<Post>("posts/1", updated);
Console.WriteLine($"  Status : {putResult}");

// ── PATCH ─────────────────────────────────────────────────────────────────────
Console.WriteLine("\n── PATCH /posts/1 ──");
HttpResult<Post> patchResult = await api.PatchAsync<Post>("posts/1", new { Title = "Patched title" });
Console.WriteLine($"  Status : {patchResult}");

// ── DELETE ────────────────────────────────────────────────────────────────────
Console.WriteLine("\n── DELETE /posts/1 ──");
HttpResult<string> deleteResult = await api.DeleteAsync("posts/1");
Console.WriteLine($"  Status : {deleteResult}");

// ── Unwrap / GetValueOrDefault helpers ────────────────────────────────────────
Console.WriteLine("\n── Unwrap helper ──");
try
{
    Post post = (await api.GetAsync<Post>("posts/1")).Unwrap();
    Console.WriteLine($"  Unwrapped title : {post.Title}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"  Unwrap threw : {ex.Message}");
}

// ── Bearer-token client ───────────────────────────────────────────────────────
Console.WriteLine("\n── Bearer-token client (GET /posts/2) ──");
using IWrappedHttpClient authApi = new HttpClientBuilder()
    .WithBaseUrl("https://jsonplaceholder.typicode.com")
    .WithBearerToken("super-secret-token-here")
    .WithTimeoutSeconds(10)
    .Build();

HttpResult<Post> authResult = await authApi.GetAsync<Post>("posts/2");
Console.WriteLine($"  Status : {authResult}");
if (authResult.IsSuccess)
    Console.WriteLine($"  UserId : {authResult.Data!.UserId}");

Console.WriteLine("\nDone.");

// ════════════════════════════════════════════════════════════════════════════
// Workflow Runner
// Reads games.yaml and claims any new promo codes found via Selenium + HTTP.
// ════════════════════════════════════════════════════════════════════════════
const string configFile = "games.yaml";
if (File.Exists(configFile))
{
    Console.WriteLine("\n=== Workflow Runner ===\n");
    WorkflowRunner runner = new WorkflowRunner(configFile, "claimed_codes.db");
    await runner.RunAsync();
}

// ════════════════════════════════════════════════════════════════════════════
// Selenium Demo
// Requires Chrome, Firefox, or Edge to be installed.
// Set RUN_SELENIUM=true to execute.
// ════════════════════════════════════════════════════════════════════════════
if (Environment.GetEnvironmentVariable("RUN_SELENIUM") == "true")
    RunSeleniumDemo();

static void RunSeleniumDemo()
{
    Console.WriteLine("\n=== SeleniumWrapper Demo ===\n");

    using WrappedWebDriver browser = new SeleniumDriverBuilder()
        .WithChrome()
        .Headless()
        .WithWindowSize(1280, 900)
        .WithDefaultExplicitWait(TimeSpan.FromSeconds(10))
        .WithPageLoadTimeout(TimeSpan.FromSeconds(30))
        .Build();

    Console.WriteLine("── Navigate to example.com ──");
    SeleniumResult<string> navResult = browser.NavigateTo("https://example.com");
    Console.WriteLine($"  Final URL : {navResult.GetValueOrDefault("(error)")}");
    Console.WriteLine($"  Title     : {browser.Title}");

    Console.WriteLine("\n── Find <h1> ──");
    SeleniumResult<IWebElement> h1 = browser.FindElement(By.TagName("h1"));
    if (h1.IsSuccess)
        Console.WriteLine($"  Text : {h1.Data!.Text}");
    else
        Console.WriteLine($"  Error : {h1.ErrorMessage}");

    SeleniumResult<string> text = browser.GetText(By.TagName("h1"));
    Console.WriteLine($"  GetText  : {text}");

    Console.WriteLine("\n── Screenshot ──");
    SeleniumResult<string> shot = browser.TakeScreenshot("example_screenshot.png");
    Console.WriteLine($"  Saved to : {shot}");

    Console.WriteLine("\n── Execute JS ──");
    SeleniumResult<object?> jsResult = browser.ExecuteScript("return document.title;");
    Console.WriteLine($"  document.title = {jsResult.GetValueOrDefault("(error)")}");

    Console.WriteLine("\n── WaitForElement ──");
    SeleniumResult<IWebElement> waited = browser.WaitForElement(
        By.TagName("h1"),
        timeout: TimeSpan.FromSeconds(5));
    Console.WriteLine($"  Status : {waited}");

    Console.WriteLine("\n── Cookies ──");
    browser.AddCookie("session", "abc123");
    SeleniumResult<Cookie?> cookie = browser.GetCookie("session");
    Console.WriteLine($"  session = {cookie.GetValueOrDefault()?.Value ?? "(not found)"}");
    browser.DeleteCookie("session");

    Console.WriteLine("\nSelenium demo done.");
}
