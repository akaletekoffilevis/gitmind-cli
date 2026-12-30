using GitMind.Domain.Interfaces;
using GitMind.Infrastructure.Git;

namespace GitMind.Infrastructure.Git;

public class GitServiceFactory : IGitServiceFactory
{
    private readonly GitProcessRunner _runner;

    public GitServiceFactory(GitProcessRunner runner)
    {
        _runner = runner;
    }

    public IGitDiffReader CreateDiffReader(string rootPath) => new GitDiffReader(_runner, rootPath);
    public IGitStagingService CreateStagingService(string rootPath) => new GitStagingService(_runner, rootPath);
    public IGitCommitService CreateCommitService(string rootPath) => new GitCommitService(_runner, rootPath);
    public IGitBranchService CreateBranchService(string rootPath) => new GitBranchService(_runner, rootPath);
    public IGitRemoteService CreateRemoteService(string rootPath) => new GitRemoteService(_runner, rootPath);
    public ISyncService CreateSyncService(string rootPath) => new GitSyncService(_runner, rootPath);
}