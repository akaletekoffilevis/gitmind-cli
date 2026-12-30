using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitCommitService : IGitCommitService
{
    private readonly GitProcessRunner _runner;
    private readonly string _rootPath;

    public GitCommitService(GitProcessRunner runner, string rootPath)
    {
        _runner = runner;
        _rootPath = rootPath;
    }

    public async Task<CommitResult> CommitAsync(string message, CancellationToken cancellationToken = default)
    {
        // Check if anything is staged
        var (stagedExit, stagedOut, _) = await _runner.RunAsync("diff --cached --name-only", _rootPath, cancellationToken);
        if (stagedExit != 0 || string.IsNullOrWhiteSpace(stagedOut))
            throw new InvalidOperationException("No staged changes to commit.");

        var filesChanged = stagedOut.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;

        // Escape message
        var escaped = message.Replace("\"", "\\\"");
        var (commitExit, commitOut, commitErr) = await _runner.RunAsync(
            $"commit -m \"{escaped}\"", _rootPath, cancellationToken);

        if (commitExit != 0)
            throw new InvalidOperationException($"Commit failed: {commitErr}");

        // Get commit hash
        var (_, hashOut, _) = await _runner.RunAsync("rev-parse HEAD", _rootPath, cancellationToken);
        var hash = hashOut.Trim();

        return new CommitResult(hash, message, filesChanged);
    }
}