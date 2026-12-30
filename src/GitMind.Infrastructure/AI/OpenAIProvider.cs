using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.AI;

public class OpenAIProvider : IAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;

    public string Name => "openai";

    public OpenAIProvider(HttpClient httpClient, string apiKey, string model = "gpt-4o-mini")
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _model = model;
    }

    public async Task<AIResponse> GenerateAsync(AIRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            return new AIResponse(string.Empty, false, "OpenAI API key not configured.");

        var url = "https://api.openai.com/v1/chat/completions";

        var body = new
        {
            model = _model,
            messages = new[]
            {
                new { role = "system", content = request.SystemPrompt },
                new { role = "user", content = request.UserPrompt }
            },
            temperature = request.Temperature,
            max_tokens = request.MaxTokens
        };

        try
        {
            var requestMsg = new HttpRequestMessage(HttpMethod.Post, url);
            requestMsg.Headers.Add("Authorization", $"Bearer {_apiKey}");
            requestMsg.Content = JsonContent.Create(body);

            var response = await _httpClient.SendAsync(requestMsg, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                return new AIResponse(string.Empty, false, $"OpenAI API error ({response.StatusCode}): {responseText}");

            using var doc = JsonDocument.Parse(responseText);
            var text = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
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