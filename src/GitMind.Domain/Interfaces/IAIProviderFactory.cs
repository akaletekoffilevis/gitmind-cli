using GitMind.Domain.Interfaces;

namespace GitMind.Domain.Interfaces;

public interface IAIProviderFactory
{
    IAIProvider Create(string providerName, string apiKey, string model);
}