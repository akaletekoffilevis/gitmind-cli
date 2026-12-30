using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.AI;

public class GeminiProvider : IAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;

    public string Name => "gemini";

    public GeminiProvider(HttpClient httpClient, string apiKey, string model = "gemini-3-flash-preview")
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _model = model;
    }

    public async Task<AIResponse> GenerateAsync(AIRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            return new AIResponse(string.Empty, false, "Gemini API key not configured. Run 'gitmind config set ai.api_key <key>'.");

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

        var body = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = request.SystemPrompt + "\n\n" + request.UserPrompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = request.Temperature,
                maxOutputTokens = request.MaxTokens
            }
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(url, body, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                return new AIResponse(string.Empty, false, $"Gemini API error ({response.StatusCode}): {responseText}");

            using var doc = JsonDocument.Parse(responseText);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return new AIResponse(text ?? string.Empty, true);
        }
        catch (HttpRequestException ex)
        {
            return new AIResponse(string.Empty, false, $"Network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return new AIResponse(string.Empty, false, $"Error: {ex.Message}");
        }
    }
}