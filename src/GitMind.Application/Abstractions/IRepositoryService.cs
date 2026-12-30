using GitMind.Domain.Entities;
using GitMind.Shared.Results;

namespace GitMind.Application.Abstractions;

public interface IRepositoryService
{
    Task<Result<DTOs.RepositoryDto>> GetCurrentRepositoryAsync(string? path, CancellationToken cancellationToken = default);
}