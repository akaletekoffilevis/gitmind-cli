using GitMind.Shared.Results;
using Xunit;

namespace GitMind.Shared.Tests;

public class ResultTests
{
    [Fact]
    public void Result_Success_HasNoError()
    {
        var result = Result.Success();
        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Result_Failure_HasError()
    {
        var result = Result.Failure("boom");
        Assert.False(result.IsSuccess);
        Assert.Equal("boom", result.Error);
    }

    [Fact]
    public void ResultT_Success_StoresValue()
    {
        var result = Result<int>.Success(42);
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }
}