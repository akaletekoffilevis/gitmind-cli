using GitMind.Domain.Interfaces;
using GitMind.Infrastructure.Git;

namespace GitMind.Infrastructure.Git;

public class GitRepositoryFactory : IGitRepositoryFactory
{
    private readonly GitProcessRunner _runner;

    public GitRepositoryFactory(GitProcessRunner runner)
    {
        _runner = runner;
    }

    public IGitRepository Create(string rootPath) => new GitRepository(rootPath, _runner);
}