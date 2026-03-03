namespace HttpClientWrapper.Workflow;

public static class TemplateEngine
{
    public static string Resolve(string template, Dictionary<string, string> vars)
    {
        string result = template;
        foreach ((string key, string value) in vars)
            result = result.Replace($"{{{key}}}", value, StringComparison.Ordinal);
        return result;
    }
}
