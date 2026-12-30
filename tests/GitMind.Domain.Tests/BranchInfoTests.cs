using GitMind.Domain.Entities;
using Xunit;

namespace GitMind.Domain.Tests;

public class BranchInfoTests
{
    [Fact]
    public void BranchInfo_StoresProperties()
    {
        var branch = new BranchInfo("main", true, false, "abc123");
        Assert.Equal("main", branch.Name);
        Assert.True(branch.IsCurrent);
        Assert.False(branch.IsRemote);
    }
}