using GitMind.Application.Abstractions;
using GitMind.Application.DTOs;
using GitMind.Domain.Enums;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class SyncWorkflowService : ISyncWorkflowService
{
    private readonly IGitRepositoryDetector _detector;
    private readonly IGitServiceFactory _factory;

    public SyncWorkflowService(IGitRepositoryDetector detector, IGitServiceFactory factory)
    {
        _detector = detector;
        _factory = factory;
    }

    public async Task<Result<SyncDto>> GetStatusAsync(string? remoteName, CancellationToken cancellationToken = default)
    {
        var info = await _detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
        if (info is null)
            return Result<SyncDto>.Failure("Not a Git repository.");

        var remote = remoteName ?? "origin";
        var syncService = _factory.CreateSyncService(info.RootPath);
        var status = await syncService.GetStatusAsync(remote, cancellationToken);

        return Result<SyncDto>.Success(new SyncDto(
            status.State.ToString(),
            status.CommitsAhead,
            status.CommitsBehind,
            status.RemoteName,
            status.Branch));
    }

    public async Task<Result> PushAsync(string? remoteName, CancellationToken cancellationToken = default)
    {
        var info = await _detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
        if (info is null)
            return Result.Failure("Not a Git repository.");

        var remote = remoteName ?? "origin";
        var syncService = _factory.CreateSyncService(info.RootPath);

        try
        {
            await syncService.PushAsync(remote, info.Branch ?? "main", cancellationToken);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result> PullAsync(string? remoteName, CancellationToken cancellationToken = default)
    {
        var info = await _detector.DetectAsync(Directory.GetCurrentDirectory(), cancellationToken);
        if (info is null)
            return Result.Failure("Not a Git repository.");

        var remote = remoteName ?? "origin";
        var syncService = _factory.CreateSyncService(info.RootPath);

        try
        {
            await syncService.PullAsync(remote, info.Branch ?? "main", cancellationToken);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}