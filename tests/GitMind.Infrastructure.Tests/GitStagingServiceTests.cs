using GitMind.Infrastructure.Git;
using Xunit;

namespace GitMind.Infrastructure.Tests;

public class GitStagingServiceTests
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
    public async Task StageFilesAsync_ValidFile_StagesSuccessfully()
    {
        var dir = CreateTempGitRepoWithCommit();
        File.WriteAllText(Path.Combine(dir, "file.txt"), "modified");

        var runner = new GitProcessRunner();
        var staging = new GitStagingService(runner, dir);
        await staging.StageFilesAsync(new[] { "file.txt" }, CancellationToken.None);

        // Verify staged
        var (exitCode, stdout, _) = await runner.RunAsync("diff --cached --name-only", dir, CancellationToken.None);
        Assert.Contains("file.txt", stdout);
    }

    [Fact]
    public async Task StageFilesAsync_EmptyList_DoesNothing()
    {
        var dir = CreateTempGitRepoWithCommit();
        var runner = new GitProcessRunner();
        var staging = new GitStagingService(runner, dir);
        await staging.StageFilesAsync(Array.Empty<string>(), CancellationToken.None);
        // Should not throw
    }
}