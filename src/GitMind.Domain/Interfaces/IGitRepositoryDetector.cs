using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitRepositoryDetector
{
    Task<RepositoryInfo?> DetectAsync(string path, CancellationToken cancellationToken = default);
}