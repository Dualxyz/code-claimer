using HttpClientWrapper.Http;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace HttpClientWrapper.Workflow;

public sealed class WorkflowRunner
{
    private readonly string _configFile;
    private readonly string _dbPath;

    public WorkflowRunner(string configFile, string dbPath)
    {
        _configFile = configFile;
        _dbPath = dbPath;
    }

    public async Task RunAsync()
    {
        string yaml = File.ReadAllText(_configFile);
        IDeserializer deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        
        WorkflowConfig config = deserializer.Deserialize<WorkflowConfig>(yaml);

        using CodeTracker tracker = new CodeTracker(_dbPath);
        using IWrappedHttpClient httpClient = new HttpClientBuilder()
            .WithTimeoutSeconds(30)
            .Build();

        foreach (GameConfig game in config.Games)
        {
            Console.WriteLine($"Game: {game.Name}");

            List<string> allCodes = CodeScraper.Scrape(game.Scrape);
            Console.WriteLine($"  Found {allCodes.Count} code(s)" +
                (allCodes.Count > 0 ? $": {string.Join(", ", allCodes)}" : "."));

            List<string> newCodes = [];
            foreach (string code in allCodes)
            {
                bool claimed = await tracker.IsClaimedAsync(game.Name, code);
                if (!claimed)
                    newCodes.Add(code);
            }

            Console.WriteLine($"  {newCodes.Count} new (unclaimed) code(s).");

            foreach (string code in newCodes)
            {
                Console.WriteLine($"  Claiming: {code}");
                Dictionary<string, string> vars = new Dictionary<string, string> { ["code"] = code };
                bool success = true;

                foreach (StepConfig step in game.Claim.Steps)
                {
                    Console.WriteLine($"    Step: {step.Name}");
                    string resolvedUrl = TemplateEngine.Resolve(step.Url, vars);

                    // Resolve body values
                    Dictionary<string, string>? resolvedBody = null;
                    if (step.Body is not null)
                    {
                        resolvedBody = new Dictionary<string, string>();
                        foreach ((string k, string v) in step.Body)
                            resolvedBody[k] = TemplateEngine.Resolve(v, vars);
                    }

                    // Resolve header values
                    Dictionary<string, string> resolvedHeaders = new Dictionary<string, string>();
                    if (step.Headers is not null)
                    {
                        foreach ((string k, string v) in step.Headers)
                            resolvedHeaders[k] = TemplateEngine.Resolve(v, vars);
                    }

                    // Apply cookies (step-level overrides claim-level)
                    string? cookieFile = step.CookieFile ?? game.Claim.CookieFile;
                    if (cookieFile is not null && File.Exists(cookieFile))
                    {
                        string cookieHeader = LoadNetscapeCookies(cookieFile);
                        if (!string.IsNullOrEmpty(cookieHeader))
                            resolvedHeaders["Cookie"] = cookieHeader;
                    }

                    using HttpRequestMessage request =
                        new HttpRequestMessage(new HttpMethod(step.Method), resolvedUrl);

                    foreach ((string k, string v) in resolvedHeaders)
                        request.Headers.TryAddWithoutValidation(k, v);

                    if (resolvedBody is not null && !string.Equals(step.Method, "GET", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(step.ContentType, "form", StringComparison.OrdinalIgnoreCase))
                        {
                            request.Content = new FormUrlEncodedContent(resolvedBody);
                        }
                        else
                        {
                            string json = JsonSerializer.Serialize(resolvedBody);
                            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                        }
                    }

                    HttpResult<JsonElement> result = await httpClient.SendAsync<JsonElement>(request);

                    if (!result.IsSuccess)
                    {
                        Console.WriteLine($"    Step '{step.Name}' failed: {result.ErrorMessage}");
                        success = false;
                        break;
                    }

                    // Extract variables from JSON response
                    if (step.Extract is not null && result.Data.ValueKind != JsonValueKind.Undefined)
                    {
                        foreach ((string jsonKey, string varName) in step.Extract)
                        {
                            if (result.Data.TryGetProperty(jsonKey, out JsonElement value))
                                vars[varName] = value.GetString() ?? value.ToString();
                        }
                    }

                    Console.WriteLine($"    Step '{step.Name}' succeeded.");
                }

                if (success)
                {
                    await tracker.MarkClaimedAsync(game.Name, code);
                    Console.WriteLine($"  Code '{code}' claimed.");
                }
                else
                {
                    Console.WriteLine($"  Code '{code}' skipped (will retry next run).");
                }
            }
        }
    }

    // Parses Netscape-format cookie files (tab-delimited, 7 fields per line).
    private static string LoadNetscapeCookies(string path)
    {
        List<string> pairs = [];
        foreach (string line in File.ReadLines(path))
        {
            if (line.StartsWith('#') || string.IsNullOrWhiteSpace(line))
                continue;

            string[] fields = line.Split('\t');
            if (fields.Length >= 7)
                pairs.Add($"{fields[5]}={fields[6]}");
        }
        return string.Join("; ", pairs);
    }
}
