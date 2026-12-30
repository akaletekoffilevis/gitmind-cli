using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitRepository
{
    Task<RepositoryStatus> GetStatusAsync(CancellationToken cancellationToken = default);
    Task<string> GetBranchAsync(CancellationToken cancellationToken = default);
}