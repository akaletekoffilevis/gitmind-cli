using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using GitMind.Domain.Entities;
using GitMind.Domain.Enums;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class GitDiffService : IGitDiffService
{
    private readonly IGitRepositoryDetector _detector;
    private readonly IGitServiceFactory _factory;

    public GitDiffService(IGitRepositoryDetector detector, IGitServiceFactory factory)
    {
        _detector = detector;
        _factory = factory;
    }

    public async Task<Result<DiffDto>> GetDiffAsync(bool staged, string? path, CancellationToken cancellationToken = default)
    {
        var info = await _detector.DetectAsync(path ?? Directory.GetCurrentDirectory(), cancellationToken);
        if (info is null)
            return Result<DiffDto>.Failure("Not a Git repository.");

        var reader = _factory.CreateDiffReader(info.RootPath);
        var diff = await reader.GetDiffAsync(staged, cancellationToken);

        var files = diff.Files.Select(f => new DiffFileDto(f.Path, f.ChangeType.ToString(), f.OldPath)).ToList();
        var dto = new DiffDto(files, diff.RawDiff, diff.TotalInsertions, diff.TotalDeletions);

        return Result<DiffDto>.Success(dto);
    }
}