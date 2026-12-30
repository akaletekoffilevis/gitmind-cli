using GitMind.Domain.Entities;
using GitMind.Domain.Enums;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitDiffReader : IGitDiffReader
{
    private readonly GitProcessRunner _runner;
    private readonly string _rootPath;

    public GitDiffReader(GitProcessRunner runner, string rootPath)
    {
        _runner = runner;
        _rootPath = rootPath;
    }

    public async Task<GitDiff> GetDiffAsync(bool staged, CancellationToken cancellationToken = default)
    {
        var cachedFlag = staged ? "--cached" : "";

        // Get name-status
        var (exitCode, nameStatus, _) = await _runner.RunAsync(
            $"diff {cachedFlag} --name-status".Trim(), _rootPath, cancellationToken);

        var files = new List<GitFileChange>();
        if (exitCode == 0 && !string.IsNullOrWhiteSpace(nameStatus))
        {
            foreach (var line in nameStatus.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split('\t');
                if (parts.Length < 2) continue;

                var status = parts[0].Trim();
                var path = parts.Length > 2 ? parts[2].Trim() : parts[1].Trim();
                var oldPath = parts.Length > 2 ? parts[1].Trim() : null;

                var changeType = status[0] switch
                {
                    'A' => FileChangeType.Added,
                    'M' => FileChangeType.Modified,
                    'D' => FileChangeType.Deleted,
                    'R' => FileChangeType.Renamed,
                    _ => FileChangeType.Modified
                };

                files.Add(new GitFileChange(path, changeType, oldPath));
            }
        }

        // Also check untracked files if not staged
        if (!staged)
        {
            var (utExit, utOut, _) = await _runner.RunAsync("ls-files --others --exclude-standard", _rootPath, cancellationToken);
            if (utExit == 0 && !string.IsNullOrWhiteSpace(utOut))
            {
                foreach (var line in utOut.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var trimmed = line.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                        files.Add(new GitFileChange(trimmed, FileChangeType.Untracked, null));
                }
            }
        }

        // Get raw diff
        var (_, rawDiff, _) = await _runner.RunAsync($"diff {cachedFlag}".Trim(), _rootPath, cancellationToken);

        // Count insertions/deletions
        int insertions = 0, deletions = 0;
        foreach (var line in rawDiff.Split('\n'))
        {
            if (line.StartsWith('+') && !line.StartsWith("+++")) insertions++;
            if (line.StartsWith('-') && !line.StartsWith("---")) deletions++;
        }

        return new GitDiff(files, rawDiff, insertions, deletions);
    }
}