using System.Net.Http;
using GitMind.Domain.Interfaces;
using GitMind.Infrastructure.AI;

namespace GitMind.Infrastructure.AI;

public class AIProviderFactory : IAIProviderFactory
{
    private readonly HttpClient _httpClient;

    public AIProviderFactory(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public IAIProvider Create(string providerName, string apiKey, string model)
    {
        return providerName.ToLowerInvariant() switch
        {
            "gemini" => new GeminiProvider(_httpClient, apiKey, string.IsNullOrEmpty(model) ? "gemini-3-flash-preview" : model),
            "openai" => new OpenAIProvider(_httpClient, apiKey, string.IsNullOrEmpty(model) ? "gpt-4o-mini" : model),
            "anthropic" => new AnthropicProvider(_httpClient, apiKey, string.IsNullOrEmpty(model) ? "claude-sonnet-4-20250514" : model),
            _ => throw new NotSupportedException($"AI provider '{providerName}' is not supported.")
        };
    }
}