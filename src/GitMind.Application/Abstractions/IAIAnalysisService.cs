using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Abstractions;

public interface IAIAnalysisService
{
    Task<Result<string>> GenerateCommitMessageAsync(string diff, string language, CancellationToken cancellationToken = default);
    Task<Result<string>> AnalyzeChangesAsync(string diff, CancellationToken cancellationToken = default);
}