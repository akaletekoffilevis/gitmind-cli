using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitBranchService
{
    Task<IReadOnlyList<BranchInfo>> ListAsync(bool includeRemote, CancellationToken cancellationToken = default);
    Task CreateAsync(string name, CancellationToken cancellationToken = default);
    Task SwitchAsync(string name, CancellationToken cancellationToken = default);
    Task DeleteAsync(string name, bool force, CancellationToken cancellationToken = default);
}