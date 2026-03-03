namespace HttpClientWrapper.Tests.Selenium;

public sealed class SeleniumResultTests
{
    [Fact]
    public void Ok_SetsIsSuccessTrue()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Ok("data");
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Ok_SetsData()
    {
        SeleniumResult<int> result = SeleniumResult<int>.Ok(42);
        Assert.Equal(42, result.Data);
    }

    [Fact]
    public void Fail_SetsIsSuccessFalse()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Fail("error");
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Fail_SetsErrorMessage()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Fail("something went wrong");
        Assert.Equal("something went wrong", result.ErrorMessage);
    }

    [Fact]
    public void Fail_WithException_StoresException()
    {
        InvalidOperationException ex = new("boom");
        SeleniumResult<string> result = SeleniumResult<string>.Fail("error", ex);
        Assert.Same(ex, result.Exception);
    }

    [Fact]
    public void Unwrap_ReturnsData_WhenSuccess()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Ok("value");
        Assert.Equal("value", result.Unwrap());
    }

    [Fact]
    public void Unwrap_Throws_WhenFailed()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Fail("oops");
        Assert.Throws<InvalidOperationException>(() => result.Unwrap());
    }

    [Fact]
    public void GetValueOrDefault_ReturnsData_WhenSuccess()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Ok("value");
        Assert.Equal("value", result.GetValueOrDefault("fallback"));
    }

    [Fact]
    public void GetValueOrDefault_ReturnsFallback_WhenFailed()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Fail("error");
        Assert.Equal("fallback", result.GetValueOrDefault("fallback"));
    }

    [Fact]
    public void ToString_OkFormat()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Ok("hello");
        Assert.StartsWith("[OK]", result.ToString());
        Assert.Contains("hello", result.ToString());
    }

    [Fact]
    public void ToString_FailFormat()
    {
        SeleniumResult<string> result = SeleniumResult<string>.Fail("something failed");
        Assert.StartsWith("[FAIL]", result.ToString());
        Assert.Contains("something failed", result.ToString());
    }
}
