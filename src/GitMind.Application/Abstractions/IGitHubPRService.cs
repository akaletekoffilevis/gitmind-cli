using System.Text.Json;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Abstractions;

public interface IGitHubPRService
{
    Task<Result<string>> CreatePullRequestAsync(
        string title, string body, string head, string baseBranch,
        CancellationToken cancellationToken = default);
    Task<Result<string>> GetRepositoryInfoAsync(CancellationToken cancellationToken = default);
}