using GitMind.Infrastructure.Git;
using Xunit;

namespace GitMind.Infrastructure.Tests;

public class GitDiffReaderTests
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
    public async Task GetDiffAsync_InRepoWithChanges_ReturnsDiff()
    {
        var dir = CreateTempGitRepoWithCommit();
        File.WriteAllText(Path.Combine(dir, "file.txt"), "modified content");

        var runner = new GitProcessRunner();
        var reader = new GitDiffReader(runner, dir);
        var diff = await reader.GetDiffAsync(false, CancellationToken.None);

        Assert.NotEmpty(diff.Files);
        Assert.Contains(diff.Files, f => f.Path == "file.txt");
    }

    [Fact]
    public async Task GetDiffAsync_NoChanges_ReturnsEmpty()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var reader = new GitDiffReader(runner, dir);
        var diff = await reader.GetDiffAsync(false, CancellationToken.None);

        Assert.Empty(diff.Files);
    }
}