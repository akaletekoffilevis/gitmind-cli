using GitMind.Infrastructure.Git;
using Xunit;

namespace GitMind.Infrastructure.Tests;

public class GitRemoteServiceTests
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
    public async Task ListAsync_InRepoWithRemote_ReturnsRemotes()
    {
        var dir = CreateTempGitRepoWithCommit();
        await RunGitAsync(dir, "remote add origin https://example.com/repo.git");

        var runner = new GitProcessRunner();
        var service = new GitRemoteService(runner, dir);
        var remotes = await service.ListAsync(CancellationToken.None);

        Assert.NotEmpty(remotes);
        Assert.Contains(remotes, r => r.Name == "origin");
    }

    [Fact]
    public async Task ListAsync_NoRemotes_ReturnsEmpty()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var service = new GitRemoteService(runner, dir);
        var remotes = await service.ListAsync(CancellationToken.None);

        Assert.Empty(remotes);
    }

    [Fact]
    public async Task AddAsync_ValidRemote_AddsSuccessfully()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var service = new GitRemoteService(runner, dir);

        await service.AddAsync("origin", "https://example.com/repo.git", CancellationToken.None);

        var remotes = await service.ListAsync(CancellationToken.None);
        Assert.Contains(remotes, r => r.Name == "origin");
    }
}