using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IGitDiffReader
{
    Task<GitDiff> GetDiffAsync(bool staged, CancellationToken cancellationToken = default);
}