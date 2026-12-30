using GitMind.Infrastructure.Git;
using Xunit;

namespace GitMind.Infrastructure.Tests;

public class GitBranchServiceTests
{
    private static async Task RunGitAsync(string dir, string args)
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "git", Arguments = args, WorkingDirectory = dir,
            RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true
        };
        using var p = System.Diagnostics.Process.Start(psi)!;
        await p.WaitForExitAsync();
    }

    private static string CreateTempGitRepoWithCommit()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        RunGitAsync(dir, "init").GetAwaiter().GetResult();
        RunGitAsync(dir, "config user.email test@test.com").GetAwaiter().GetResult();
        RunGitAsync(dir, "config user.name Test").GetAwaiter().GetResult();
        File.WriteAllText(Path.Combine(dir, "file.txt"), "initial");
        RunGitAsync(dir, "add file.txt").GetAwaiter().GetResult();
        RunGitAsync(dir, "commit -m initial").GetAwaiter().GetResult();
        return dir;
    }

    [Fact]
    public async Task ListAsync_InRepo_ReturnsBranches()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var service = new GitBranchService(runner, dir);
        var branches = await service.ListAsync(false, CancellationToken.None);

        Assert.NotEmpty(branches);
        Assert.Contains(branches, b => b.IsCurrent);
    }

    [Fact]
    public async Task CreateAsync_ValidName_CreatesBranch()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var service = new GitBranchService(runner, dir);

        await service.CreateAsync("feature/test", CancellationToken.None);

        var branches = await service.ListAsync(false, CancellationToken.None);
        Assert.Contains(branches, b => b.Name == "feature/test");
    }

    [Fact]
    public async Task CreateAsync_InvalidName_Throws()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var service = new GitBranchService(runner, dir);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAsync("invalid branch name!", CancellationToken.None));
    }
}