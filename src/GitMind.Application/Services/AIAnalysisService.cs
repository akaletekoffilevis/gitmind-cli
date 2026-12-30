using System.Text.Json;
using System.Text.Json.Nodes;
using GitMind.Application.Abstractions;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class AIAnalysisService : IAIAnalysisService
{
    private readonly IAIProviderFactory _factory;
    private readonly HttpClient _httpClient;

    public AIAnalysisService(IAIProviderFactory factory, HttpClient httpClient)
    {
        _factory = factory;
        _httpClient = httpClient;
    }

    private (string Provider, string ApiKey, string Model, string Language) ReadConfig()
    {
        var configFile = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");
        if (!File.Exists(configFile))
            return ("gemini", "", "gemini-2.0-flash", "fr");

        try
        {
            var json = File.ReadAllText(configFile);
            var node = JsonNode.Parse(json);
            var provider = node?["ai"]?["provider"]?.GetValue<string>() ?? "gemini";
            var apiKey = node?["ai"]?["api_key"]?.GetValue<string>() ?? "";
            // Also check env var
            if (string.IsNullOrEmpty(apiKey))
                apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "";
            var model = node?["ai"]?["model"]?.GetValue<string>() ?? "gemini-3-flash-preview";
            var language = node?["ai"]?["language"]?.GetValue<string>() ?? "fr";
            return (provider, apiKey, model, language);
        }
        catch
        {
            return ("gemini", "", "gemini-2.0-flash", "fr");
        }
    }

    public async Task<Result<string>> GenerateCommitMessageAsync(string diff, string language, CancellationToken cancellationToken = default)
    {
        var (provider, apiKey, model, configLanguage) = ReadConfig();
        if (string.IsNullOrEmpty(apiKey))
            return Result<string>.Failure("API key not configured. Run 'gitmind config set ai.api_key <key>' or set GEMINI_API_KEY env var.");

        // Use config language if not explicitly provided
        if (string.IsNullOrEmpty(language))
            language = configLanguage;

        var aiProvider = _factory.Create(provider, apiKey, model);

        var systemPrompt = $"""
            You are a Git commit message generator. Generate a professional commit message following Conventional Commits format.
            Language: {language}
            Rules:
            - Use format: type(scope): description
            - Types: feat, fix, docs, style, refactor, perf, test, build, ci, chore, revert
            - Keep subject line under 72 characters
            - Add a body with bullet points for multiple changes
            - Only describe changes that are actually in the diff
            - Do not invent features not present in the diff
            - Respond with ONLY the commit message, no extra text
            """;

        var userPrompt = $"Generate a commit message for these changes:\n\n{diff}";

        var response = await aiProvider.GenerateAsync(new Domain.Entities.AIRequest(systemPrompt, userPrompt), cancellationToken);

        if (!response.Success)
            return Result<string>.Failure(response.Error ?? "AI generation failed.");

        return Result<string>.Success(response.Content.Trim());
    }

    public async Task<Result<string>> AnalyzeChangesAsync(string diff, CancellationToken cancellationToken = default)
    {
        var (provider, apiKey, model, language) = ReadConfig();
        if (string.IsNullOrEmpty(apiKey))
            return Result<string>.Failure("API key not configured.");

        var aiProvider = _factory.Create(provider, apiKey, model);

        var systemPrompt = $"""
            You are a Git diff analyzer. Analyze the following changes and provide a summary.
            Language: {language}
            Rules:
            - Summarize what changed and why
            - Identify the type of change (feature, fix, refactor, etc.)
            - List affected files
            - Be concise and factual
            - Only describe changes present in the diff
            """;

        var userPrompt = $"Analyze these changes:\n\n{diff}";

        var response = await aiProvider.GenerateAsync(new Domain.Entities.AIRequest(systemPrompt, userPrompt), cancellationToken);

        if (!response.Success)
            return Result<string>.Failure(response.Error ?? "AI analysis failed.");

        return Result<string>.Success(response.Content.Trim());
    }
}