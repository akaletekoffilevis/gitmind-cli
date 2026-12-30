using GitMind.Domain.Entities;
using GitMind.Infrastructure.Git;
using Xunit;

namespace GitMind.Infrastructure.Tests;

public class GitRepositoryDetectorTests
{
    private static async Task RunGitAsync(string dir, string args)
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "git",
            Arguments = args,
            WorkingDirectory = dir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = System.Diagnostics.Process.Start(psi)!;
        await p.WaitForExitAsync();
    }

    [Fact]
    public async Task DetectAsync_InGitRepo_ReturnsInfo()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        await RunGitAsync(dir, "init");
        await RunGitAsync(dir, "config user.email test@test.com");
        await RunGitAsync(dir, "config user.name Test");

        var detector = new GitRepositoryDetector(new GitProcessRunner());
        var info = await detector.DetectAsync(dir, CancellationToken.None);

        Assert.NotNull(info);
        Assert.Equal(Path.GetFullPath(dir), Path.GetFullPath(info.RootPath), StringComparer.OrdinalIgnoreCase);
        Assert.False(info.HasCommits);
    }

    [Fact]
    public async Task DetectAsync_NotInGitRepo_ReturnsNull()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);

        var detector = new GitRepositoryDetector(new GitProcessRunner());
        var info = await detector.DetectAsync(dir, CancellationToken.None);

        Assert.Null(info);
    }
}