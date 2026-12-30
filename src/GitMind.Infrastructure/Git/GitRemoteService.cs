using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitRemoteService : IGitRemoteService
{
    private readonly GitProcessRunner _runner;
    private readonly string _rootPath;

    public GitRemoteService(GitProcessRunner runner, string rootPath)
    {
        _runner = runner;
        _rootPath = rootPath;
    }

    public async Task<IReadOnlyList<RemoteInfo>> ListAsync(CancellationToken cancellationToken = default)
    {
        var (exitCode, stdout, _) = await _runner.RunAsync("remote -v", _rootPath, cancellationToken);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
            return Array.Empty<RemoteInfo>();

        var remotes = new Dictionary<string, (string Fetch, string Push)>();
        foreach (var line in stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3) continue;

            var name = parts[0];
            var url = parts[1];
            var type = parts[2].Trim('(', ')');

            if (!remotes.ContainsKey(name))
                remotes[name] = ("", "");

            var (fetch, push) = remotes[name];
            if (type == "fetch") fetch = url;
            else if (type == "push") push = url;
            remotes[name] = (fetch, push);
        }

        return remotes.Select(kv => new RemoteInfo(kv.Key, kv.Value.Fetch, kv.Value.Push)).ToList();
    }

    public async Task AddAsync(string name, string url, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, stderr) = await _runner.RunAsync($"remote add {name} {url}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Failed to add remote: {stderr}");
    }

    public async Task<bool> CheckConnectionAsync(string name, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, _) = await _runner.RunAsync($"ls-remote {name}", _rootPath, cancellationToken);
        return exitCode == 0;
    }
}