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

    private string GlobalConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gitmind", "global.json");

    private (string Provider, string ApiKey, string Model, string Language) ReadConfig()
    {
        string provider = "gemini", apiKey = "", model = "gemini-3-flash-preview", language = "fr";

        // 1. Read global config (API key, provider, model, language)
        if (File.Exists(GlobalConfigPath))
        {
            try
            {
                var json = File.ReadAllText(GlobalConfigPath);
                var node = JsonNode.Parse(json);
                provider = node?["ai"]?["provider"]?.GetValue<string>() ?? provider;
                var globalKey = node?["ai"]?["api_key"]?.GetValue<string>() ?? "";
                if (!string.IsNullOrEmpty(globalKey)) apiKey = globalKey;
                model = node?["ai"]?["model"]?.GetValue<string>() ?? model;
                language = node?["ai"]?["language"]?.GetValue<string>() ?? language;
            }
            catch { }
        }

        // 2. Read project config (overrides non-secret settings)
        var projectConfig = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");
        if (File.Exists(projectConfig))
        {
            try
            {
                var json = File.ReadAllText(projectConfig);
                var node = JsonNode.Parse(json);
                var projProvider = node?["ai"]?["provider"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(projProvider)) provider = projProvider;
                // Only use project API key if global is empty
                if (string.IsNullOrEmpty(apiKey))
                    apiKey = node?["ai"]?["api_key"]?.GetValue<string>() ?? "";
                var projModel = node?["ai"]?["model"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(projModel)) model = projModel;
                var projLang = node?["ai"]?["language"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(projLang)) language = projLang;
            }
            catch { }
        }

        // 3. Check env vars as fallback
        if (string.IsNullOrEmpty(apiKey))
            apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "";
        if (string.IsNullOrEmpty(apiKey))
            apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "";
        if (string.IsNullOrEmpty(apiKey))
            apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? "";

        return (provider, apiKey, model, language);
    }

    public async Task<Result<string>> GenerateCommitMessageAsync(string diff, string language, CancellationToken cancellationToken = default)
    {
        var (provider, apiKey, model, configLanguage) = ReadConfig();
        if (string.IsNullOrEmpty(apiKey))
            return Result<string>.Failure("API key not configured. Run 'gitmind config set ai.api_key <key> --global' or set GEMINI_API_KEY env var.");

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