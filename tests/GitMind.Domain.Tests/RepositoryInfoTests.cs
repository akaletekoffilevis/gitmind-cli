using GitMind.Domain.Entities;
using Xunit;

namespace GitMind.Domain.Tests;

public class RepositoryInfoTests
{
    [Fact]
    public void RepositoryInfo_StoresProperties()
    {
        var info = new RepositoryInfo("/repo", "main", false, true);
        Assert.Equal("/repo", info.RootPath);
        Assert.Equal("main", info.Branch);
        Assert.False(info.IsDetachedHead);
        Assert.True(info.HasCommits);
    }
}