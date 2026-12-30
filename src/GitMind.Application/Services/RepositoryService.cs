using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using GitMind.Domain.Entities;
using GitMind.Domain.Enums;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class RepositoryService : IRepositoryService
{
    private readonly IGitRepositoryDetector _detector;
    private readonly IGitRepositoryFactory _factory;

    public RepositoryService(IGitRepositoryDetector detector, IGitRepositoryFactory factory)
    {
        _detector = detector;
        _factory = factory;
    }

    public async Task<Result<RepositoryDto>> GetCurrentRepositoryAsync(
        string? path, CancellationToken cancellationToken = default)
    {
        var info = await _detector.DetectAsync(path ?? Directory.GetCurrentDirectory(), cancellationToken);
        if (info is null)
            return Result<RepositoryDto>.Failure("Not a Git repository.");

        var repo = _factory.Create(info.RootPath);
        var status = await repo.GetStatusAsync(cancellationToken);

        var state = info.HasCommits
            ? (info.IsDetachedHead ? RepositoryState.DetachedHead
                : (status.IsClean ? RepositoryState.Clean : RepositoryState.Dirty))
            : RepositoryState.NoCommits;

        var dto = new RepositoryDto(
            info.RootPath,
            info.Branch,
            state,
            status.StagedCount,
            status.ModifiedCount,
            status.UntrackedCount
        );

        return Result<RepositoryDto>.Success(dto);
    }
}