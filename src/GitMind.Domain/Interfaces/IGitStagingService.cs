namespace GitMind.Domain.Interfaces;

public interface IGitStagingService
{
    Task StageFilesAsync(IEnumerable<string> paths, CancellationToken cancellationToken = default);
    Task UnstageAllAsync(CancellationToken cancellationToken = default);
}