using System.Text.RegularExpressions;
using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.Git;

public class GitBranchService : IGitBranchService
{
    private readonly GitProcessRunner _runner;
    private readonly string _rootPath;

    public GitBranchService(GitProcessRunner runner, string rootPath)
    {
        _runner = runner;
        _rootPath = rootPath;
    }

    public async Task<IReadOnlyList<BranchInfo>> ListAsync(bool includeRemote, CancellationToken cancellationToken = default)
    {
        var args = includeRemote ? "branch -a" : "branch";
        var (exitCode, stdout, _) = await _runner.RunAsync(args, _rootPath, cancellationToken);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
            return Array.Empty<BranchInfo>();

        var branches = new List<BranchInfo>();
        foreach (var line in stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            bool isCurrent = trimmed.StartsWith("* ");
            var name = isCurrent ? trimmed[2..].Trim() : trimmed;
            bool isRemote = name.StartsWith("remotes/") || name.Contains('/');

            // Clean up remote prefix
            if (name.StartsWith("remotes/"))
                name = name["remotes/".Length..];

            // Get last commit hash
            var (_, hashOut, _) = await _runner.RunAsync($"rev-parse {name}", _rootPath, cancellationToken);
            var hash = hashOut.Trim();

            branches.Add(new BranchInfo(name, isCurrent, isRemote, hash));
        }

        return branches;
    }

    public async Task CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || !Regex.IsMatch(name, @"^[a-zA-Z0-9/_-]+$"))
            throw new ArgumentException($"Invalid branch name: {name}");

        var (exitCode, _, stderr) = await _runner.RunAsync($"branch {name}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Failed to create branch: {stderr}");
    }

    public async Task SwitchAsync(string name, CancellationToken cancellationToken = default)
    {
        var (exitCode, _, stderr) = await _runner.RunAsync($"switch {name}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Failed to switch branch: {stderr}");
    }

    public async Task DeleteAsync(string name, bool force, CancellationToken cancellationToken = default)
    {
        var flag = force ? "-D" : "-d";
        var (exitCode, _, stderr) = await _runner.RunAsync($"branch {flag} {name}", _rootPath, cancellationToken);
        if (exitCode != 0)
            throw new InvalidOperationException($"Failed to delete branch: {stderr}");
    }
}