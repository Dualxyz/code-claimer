namespace HttpClientWrapper.Tests.Http;

public sealed class HttpResultTests
{
    private static readonly IReadOnlyDictionary<string, IEnumerable<string>> EmptyHeaders =
        new Dictionary<string, IEnumerable<string>>();

    [Fact]
    public void Ok_SetsIsSuccessTrue()
    {
        HttpResult<string> result = HttpResult<string>.Ok("data", HttpStatusCode.OK, EmptyHeaders);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Ok_SetsData()
    {
        HttpResult<string> result = HttpResult<string>.Ok("hello", HttpStatusCode.OK, EmptyHeaders);
        Assert.Equal("hello", result.Data);
    }

    [Fact]
    public void Ok_SetsStatusCode()
    {
        HttpResult<string> result = HttpResult<string>.Ok("data", HttpStatusCode.Created, EmptyHeaders);
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
    }

    [Fact]
    public void Ok_SetsHeaders()
    {
        Dictionary<string, IEnumerable<string>> headers = new()
        {
            ["Content-Type"] = ["application/json"]
        };
        HttpResult<string> result = HttpResult<string>.Ok("data", HttpStatusCode.OK, headers);
        Assert.True(result.Headers.ContainsKey("Content-Type"));
    }

    [Fact]
    public void Fail_SetsIsSuccessFalse()
    {
        HttpResult<string> result = HttpResult<string>.Fail("error");
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Fail_SetsErrorMessage()
    {
        HttpResult<string> result = HttpResult<string>.Fail("something went wrong");
        Assert.Equal("something went wrong", result.ErrorMessage);
    }

    [Fact]
    public void Fail_DefaultStatusIs500()
    {
        HttpResult<string> result = HttpResult<string>.Fail("error");
        Assert.Equal(HttpStatusCode.InternalServerError, result.StatusCode);
    }

    [Fact]
    public void Fail_CustomStatusCode()
    {
        HttpResult<string> result = HttpResult<string>.Fail("not found", HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public void Unwrap_ReturnsData_WhenSuccess()
    {
        HttpResult<int> result = HttpResult<int>.Ok(42, HttpStatusCode.OK, EmptyHeaders);
        Assert.Equal(42, result.Unwrap());
    }

    [Fact]
    public void Unwrap_Throws_WhenFailed()
    {
        HttpResult<string> result = HttpResult<string>.Fail("oops");
        Assert.Throws<HttpRequestException>(() => result.Unwrap());
    }

    [Fact]
    public void GetValueOrDefault_ReturnsData_WhenSuccess()
    {
        HttpResult<string> result = HttpResult<string>.Ok("value", HttpStatusCode.OK, EmptyHeaders);
        Assert.Equal("value", result.GetValueOrDefault("fallback"));
    }

    [Fact]
    public void GetValueOrDefault_ReturnsFallback_WhenFailed()
    {
        HttpResult<string> result = HttpResult<string>.Fail("error");
        Assert.Equal("fallback", result.GetValueOrDefault("fallback"));
    }

    [Fact]
    public void ToString_OkFormat()
    {
        HttpResult<string> result = HttpResult<string>.Ok("data", HttpStatusCode.OK, EmptyHeaders);
        Assert.Equal("[200] OK", result.ToString());
    }

    [Fact]
    public void ToString_FailFormat()
    {
        HttpResult<string> result = HttpResult<string>.Fail("Something broke", HttpStatusCode.InternalServerError);
        Assert.StartsWith("[500] Error:", result.ToString());
        Assert.Contains("Something broke", result.ToString());
    }
}
