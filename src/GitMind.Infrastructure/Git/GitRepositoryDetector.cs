using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitRepositoryDetector : IGitRepositoryDetector
{
    private readonly GitProcessRunner _runner;

    public GitRepositoryDetector(GitProcessRunner runner)
    {
        _runner = runner;
    }

    public async Task<RepositoryInfo?> DetectAsync(string path, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, _) = await _runner.RunAsync("rev-parse --is-inside-work-tree", path, cancellationToken);
        if (exitCode != 0)
            return null;

        var (_, rootOut, _) = await _runner.RunAsync("rev-parse --show-toplevel", path, cancellationToken);
        var rootPath = rootOut.Trim();
        if (string.IsNullOrEmpty(rootPath))
            return null;

        // Branch detection
        var (branchExit, branchOut, _) = await _runner.RunAsync("symbolic-ref --short HEAD", rootPath, cancellationToken);
        string branch;
        bool isDetached = false;
        if (branchExit != 0)
        {
            // Detached HEAD — use short commit hash
            var (_, hashOut, _) = await _runner.RunAsync("rev-parse --short HEAD", rootPath, cancellationToken);
            branch = hashOut.Trim();
            isDetached = true;
        }
        else
        {
            branch = branchOut.Trim();
        }

        // Check for commits
        var (countExit, countOut, _) = await _runner.RunAsync("rev-list --count HEAD", rootPath, cancellationToken);
        bool hasCommits = countExit == 0 && int.TryParse(countOut.Trim(), out _);

        return new RepositoryInfo(rootPath, branch, isDetached, hasCommits);
    }
}