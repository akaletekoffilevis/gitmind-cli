using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class GitCommitWorkflowService : IGitCommitWorkflowService
{
    private readonly IGitRepositoryDetector _detector;
    private readonly IGitServiceFactory _factory;

    public GitCommitWorkflowService(IGitRepositoryDetector detector, IGitServiceFactory factory)
    {
        _detector = detector;
        _factory = factory;
    }

    public async Task<Result<CommitDto>> CommitAsync(string message, CancellationToken cancellationToken = default)
    {
        var info = await _detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
        if (info is null)
            return Result<CommitDto>.Failure("Not a Git repository.");

        var commitService = _factory.CreateCommitService(info.RootPath);
        try
        {
            var result = await commitService.CommitAsync(message, cancellationToken);
            return Result<CommitDto>.Success(new CommitDto(result.Hash, result.Message, result.FilesChanged));
        }
        catch (InvalidOperationException ex)
        {
            return Result<CommitDto>.Failure(ex.Message);
        }
    }
}