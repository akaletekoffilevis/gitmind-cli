using GitMind.Application.DTOs;
using GitMind.Shared.Results;

namespace GitMind.Application.Abstractions;

public interface IGitCommitWorkflowService
{
    Task<Result<CommitDto>> CommitAsync(string message, CancellationToken cancellationToken = default);
}