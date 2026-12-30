using GitMind.Domain.Entities;
using GitMind.Domain.Enums;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitSyncService : ISyncService
{
    private readonly GitProcessRunner _runner;
    private readonly string _rootPath;

    public GitSyncService(GitProcessRunner runner, string rootPath)
    {
        _runner = runner;
        _rootPath = rootPath;
    }

    public async Task<SyncStatus> GetStatusAsync(string remoteName, CancellationToken cancellationToken = default)
    {
        // Check if remote exists
        var (remoteExit, _, _) = await _runner.RunAsync($"remote get-url {remoteName}", _rootPath, cancellationToken);
        if (remoteExit != 0)
            return new SyncStatus(SyncState.NoRemote, 0, 0, null, null);

        // Get current branch
        var (_, branchOut, _) = await _runner.RunAsync("symbolic-ref --short HEAD", _rootPath, cancellationToken);
        var branch = branchOut.Trim();
        if (string.IsNullOrEmpty(branch))
            return new SyncStatus(SyncState.NoCommits, 0, 0, remoteName, null);

        // Fetch to update remote tracking
        await _runner.RunAsync($"fetch {remoteName}", _rootPath, cancellationToken);

        // Check ahead/behind
        var (revExit, revOut, _) = await _runner.RunAsync(
            $"rev-list --left-right --count HEAD...{remoteName}/{branch}", _rootPath, cancellationToken);

        if (revExit != 0)
            return new SyncStatus(SyncState.NoCommits, 0, 0, remoteName, branch);

        var parts = revOut.Split('\t', StringSplitOptions.RemoveEmptyEntries);
        int ahead = 0, behind = 0;
        if (parts.Length >= 2)
        {
            int.TryParse(parts[0].Trim(), out ahead);
            int.TryParse(parts[1].Trim(), out behind);
        }

        var state = (ahead, behind) switch
        {
            (0, 0) => SyncState.UpToDate,
            (> 0, 0) => SyncState.Ahead,
            (0, > 0) => SyncState.Behind,
            _ => SyncState.Diverged
        };

        return new SyncStatus(state, ahead, behind, remoteName, branch);
    }

    public async Task PushAsync(string remoteName, string branch, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, stderr) = await _runner.RunAsync(
            $"push {remoteName} {branch}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Push failed: {stderr}");
    }

    public async Task PullAsync(string remoteName, string branch, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, stderr) = await _runner.RunAsync(
            $"pull {remoteName} {branch}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Pull failed: {stderr}");
    }

    public async Task FetchAsync(string remoteName, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, stderr) = await _runner.RunAsync(
            $"fetch {remoteName}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Fetch failed: {stderr}");
    }
}