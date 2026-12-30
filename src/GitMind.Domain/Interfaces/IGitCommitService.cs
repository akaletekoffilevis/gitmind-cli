using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitCommitService
{
    Task<CommitResult> CommitAsync(string message, CancellationToken cancellationToken = default);
}