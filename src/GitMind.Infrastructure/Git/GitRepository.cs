using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitRepository : IGitRepository
{
    private readonly string _rootPath;
    private readonly GitProcessRunner _runner;

    public GitRepository(string rootPath, GitProcessRunner runner)
    {
        _rootPath = rootPath;
        _runner = runner;
    }

    public async Task<RepositoryStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var (exitCode, stdout, _) = await _runner.RunAsync("status --porcelain", _rootPath, cancellationToken);
        if (exitCode != 0)
            return new RepositoryStatus(true, 0, 0, 0, 0);

        int staged = 0, modified = 0, untracked = 0, deleted = 0;
        var lines = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            if (line.Length < 2) continue;
            var x = line[0]; // index status
            var y = line[1]; // working tree status

            if (x == '?' && y == '?')
            {
                untracked++;
                continue;
            }

            if (x == 'D' || y == 'D') deleted++;
            if (x != ' ' && x != '?') staged++;
            if (y != ' ' && y != '?') modified++;
        }

        var isClean = lines.Length == 0;
        return new RepositoryStatus(isClean, staged, modified, untracked, deleted);
    }

    public async Task<string> GetBranchAsync(CancellationToken cancellationToken = default)
    {
        var (exitCode, stdout, _) = await _runner.RunAsync("symbolic-ref --short HEAD", _rootPath, cancellationToken);
        if (exitCode == 0)
            return stdout.Trim();

        var (_, hashOut, _) = await _runner.RunAsync("rev-parse --short HEAD", _rootPath, cancellationToken);
        return hashOut.Trim();
    }
}