using GitMind.Application.DTOs;
using GitMind.Shared.Results;

namespace GitMind.Application.Abstractions;

public interface IGitDiffService
{
    Task<Result<DiffDto>> GetDiffAsync(bool staged, string? path, CancellationToken cancellationToken = default);
}