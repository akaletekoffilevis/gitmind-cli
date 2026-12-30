using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface ISyncService
{
    Task<SyncStatus> GetStatusAsync(string remoteName, CancellationToken cancellationToken = default);
    Task PushAsync(string remoteName, string branch, CancellationToken cancellationToken = default);
    Task PullAsync(string remoteName, string branch, CancellationToken cancellationToken = default);
    Task FetchAsync(string remoteName, CancellationToken cancellationToken = default);
}