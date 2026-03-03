namespace HttpClientWrapper.Workflow.Config;

public sealed class WorkflowConfig
{
    public List<GameConfig> Games { get; set; } = [];
}

public sealed class GameConfig
{
    public string Name { get; set; } = string.Empty;
    public ScrapeConfig Scrape { get; set; } = new();
    public ClaimConfig Claim { get; set; } = new();
}

public sealed class ScrapeConfig
{
    public string Url { get; set; } = string.Empty;
    public string Selector { get; set; } = string.Empty;
    public string? Pattern { get; set; }
}

public sealed class ClaimConfig
{
    public string? CookieFile { get; set; }
    public List<StepConfig> Steps { get; set; } = [];
}

public sealed class StepConfig
{
    public string Name { get; set; } = string.Empty;
    public string Method { get; set; } = "POST";
    public string Url { get; set; } = string.Empty;
    public string ContentType { get; set; } = "json";
    public Dictionary<string, string>? Body { get; set; }
    public Dictionary<string, string>? Headers { get; set; }
    public string? CookieFile { get; set; }
    public Dictionary<string, string>? Extract { get; set; }
}
