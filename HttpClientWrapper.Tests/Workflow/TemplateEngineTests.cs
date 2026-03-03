namespace HttpClientWrapper.Tests.Workflow;

public sealed class TemplateEngineTests
{
    [Fact]
    public void Resolve_SingleToken_Replaced()
    {
        Dictionary<string, string> vars = new() { ["name"] = "World" };
        string result = TemplateEngine.Resolve("Hello {name}", vars);
        Assert.Equal("Hello World", result);
    }

    [Fact]
    public void Resolve_MultipleTokens_AllReplaced()
    {
        Dictionary<string, string> vars = new()
        {
            ["first"] = "John",
            ["last"] = "Doe"
        };
        string result = TemplateEngine.Resolve("{first} {last}", vars);
        Assert.Equal("John Doe", result);
    }

    [Fact]
    public void Resolve_RepeatedToken_AllOccurrencesReplaced()
    {
        Dictionary<string, string> vars = new() { ["code"] = "ABC123" };
        string result = TemplateEngine.Resolve("Code: {code}, again: {code}", vars);
        Assert.Equal("Code: ABC123, again: ABC123", result);
    }

    [Fact]
    public void Resolve_UnknownToken_LeftAsIs()
    {
        Dictionary<string, string> vars = new() { ["name"] = "World" };
        string result = TemplateEngine.Resolve("Hello {missing}", vars);
        Assert.Equal("Hello {missing}", result);
    }

    [Fact]
    public void Resolve_EmptyTemplate_ReturnsEmpty()
    {
        Dictionary<string, string> vars = new() { ["key"] = "value" };
        string result = TemplateEngine.Resolve("", vars);
        Assert.Equal("", result);
    }

    [Fact]
    public void Resolve_EmptyVars_ReturnsTemplate()
    {
        Dictionary<string, string> vars = new();
        string result = TemplateEngine.Resolve("Hello {name}", vars);
        Assert.Equal("Hello {name}", result);
    }

    [Fact]
    public void Resolve_CaseSensitive_NoMatch()
    {
        Dictionary<string, string> vars = new() { ["code"] = "ABC" };
        string result = TemplateEngine.Resolve("Value: {Code}", vars);
        Assert.Equal("Value: {Code}", result);
    }
}
