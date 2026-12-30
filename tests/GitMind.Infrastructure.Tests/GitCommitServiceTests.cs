using GitMind.Infrastructure.Git;
using Xunit;

namespace GitMind.Infrastructure.Tests;

public class GitCommitServiceTests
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
    public async Task CommitAsync_WithStagedChanges_CreatesCommit()
    {
        var dir = CreateTempGitRepoWithCommit();
        File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");
        await RunGitAsync(dir, "add file.txt");

        var runner = new GitProcessRunner();
        var service = new GitCommitService(runner, dir);
        var result = await service.CommitAsync("test: add file", CancellationToken.None);

        Assert.NotNull(result.Hash);
        Assert.Equal("test: add file", result.Message);
        Assert.Equal(1, result.FilesChanged);
    }

    [Fact]
    public async Task CommitAsync_NoStagedChanges_Throws()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var service = new GitCommitService(runner, dir);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CommitAsync("test: empty", CancellationToken.None));
    }
}