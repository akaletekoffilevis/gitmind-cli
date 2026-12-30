using GitMind.Domain.Entities;

namespace GitMind.Domain.Interfaces;

public interface IAIProvider
{
    string Name { get; }
    Task<AIResponse> GenerateAsync(AIRequest request, CancellationToken cancellationToken = default);
}