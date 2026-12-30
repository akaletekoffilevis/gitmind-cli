using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitStagingService : IGitStagingService
{
    private readonly GitProcessRunner _runner;
    private readonly string _rootPath;

    public GitStagingService(GitProcessRunner runner, string rootPath)
    {
        _runner = runner;
        _rootPath = rootPath;
    }

    public async Task StageFilesAsync(IEnumerable<string> paths, CancellationToken cancellationToken = default)
    {
        var pathList = paths.ToList();
        if (pathList.Count == 0) return;

        var quoted = string.Join(" ", pathList.Select(p => $"\"{p}\""));
        var (exitCode, _, stderr) = await _runner.RunAsync($"add {quoted}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Failed to stage files: {stderr}");
    }

    public async Task UnstageAllAsync(CancellationToken cancellationToken = default)
    {
        var (exitCode, _, stderr) = await _runner.RunAsync("reset HEAD", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Failed to unstage: {stderr}");
    }
}