using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitRemoteService
{
    Task<IReadOnlyList<RemoteInfo>> ListAsync(CancellationToken cancellationToken = default);
    Task AddAsync(string name, string url, CancellationToken cancellationToken = default);
    Task<bool> CheckConnectionAsync(string name, CancellationToken cancellationToken = default);
}