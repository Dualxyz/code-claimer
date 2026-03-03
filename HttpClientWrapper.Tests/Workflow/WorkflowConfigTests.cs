using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace HttpClientWrapper.Tests.Workflow;

public sealed class WorkflowConfigTests
{
    private static WorkflowConfig Deserialize(string yaml)
    {
        IDeserializer deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        return deserializer.Deserialize<WorkflowConfig>(yaml);
    }

    private const string FullYaml = """
        games:
          - name: GameOne
            scrape:
              url: https://example.com/codes
              selector: ".promo-code"
              pattern: "[A-Z0-9]{8,12}"
            claim:
              cookieFile: cookies.txt
              steps:
                - name: login
                  method: POST
                  url: https://api.example.com/auth
                  contentType: json
                  body:
                    username: "user"
                  extract:
                    token: authToken
                - name: redeem
                  url: https://api.example.com/redeem
                  body:
                    code: "{code}"
                  headers:
                    Authorization: "Bearer {token}"
          - name: GameTwo
            scrape:
              url: https://other.com/codes
              selector: ".code"
            claim:
              steps: []
        """;

    [Fact]
    public void Deserialize_FullConfig_ParsesGames()
    {
        WorkflowConfig config = Deserialize(FullYaml);
        Assert.Equal(2, config.Games.Count);
        Assert.Equal("GameOne", config.Games[0].Name);
        Assert.Equal("GameTwo", config.Games[1].Name);
    }

    [Fact]
    public void Deserialize_ScrapeConfig_UrlAndSelector()
    {
        WorkflowConfig config = Deserialize(FullYaml);
        ScrapeConfig scrape = config.Games[0].Scrape;
        Assert.Equal("https://example.com/codes", scrape.Url);
        Assert.Equal(".promo-code", scrape.Selector);
    }

    [Fact]
    public void Deserialize_ScrapeConfig_PatternIsOptional()
    {
        WorkflowConfig config = Deserialize(FullYaml);
        Assert.Equal("[A-Z0-9]{8,12}", config.Games[0].Scrape.Pattern);
        Assert.Null(config.Games[1].Scrape.Pattern);
    }

    [Fact]
    public void Deserialize_StepConfig_DefaultMethod()
    {
        const string yaml = """
            games:
              - name: Test
                scrape:
                  url: https://example.com
                  selector: ".code"
                claim:
                  steps:
                    - name: step1
                      url: https://api.example.com/do
            """;
        WorkflowConfig config = Deserialize(yaml);
        Assert.Equal("POST", config.Games[0].Claim.Steps[0].Method);
    }

    [Fact]
    public void Deserialize_StepConfig_DefaultContentType()
    {
        const string yaml = """
            games:
              - name: Test
                scrape:
                  url: https://example.com
                  selector: ".code"
                claim:
                  steps:
                    - name: step1
                      url: https://api.example.com/do
            """;
        WorkflowConfig config = Deserialize(yaml);
        Assert.Equal("json", config.Games[0].Claim.Steps[0].ContentType);
    }

    [Fact]
    public void Deserialize_StepConfig_ExtractMapped()
    {
        WorkflowConfig config = Deserialize(FullYaml);
        StepConfig loginStep = config.Games[0].Claim.Steps[0];
        Assert.NotNull(loginStep.Extract);
        Assert.Equal("authToken", loginStep.Extract!["token"]);
    }

    [Fact]
    public void Deserialize_EmptyGames_ReturnsEmptyList()
    {
        const string yaml = "games: []";
        WorkflowConfig config = Deserialize(yaml);
        Assert.Empty(config.Games);
    }
}
