using GitMind.Application.DTOs;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Abstractions;

public interface ISyncWorkflowService
{
    Task<Result<SyncDto>> GetStatusAsync(string? remoteName, CancellationToken cancellationToken = default);
    Task<Result> PushAsync(string? remoteName, CancellationToken cancellationToken = default);
    Task<Result> PullAsync(string? remoteName, CancellationToken cancellationToken = default);
}