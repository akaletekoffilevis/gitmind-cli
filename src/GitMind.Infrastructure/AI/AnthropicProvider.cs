using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GitMind.Domain.Entities;
using GitMind.Domain.Interfaces;

namespace GitMind.Infrastructure.AI;

public class AnthropicProvider : IAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;

    public string Name => "anthropic";

    public AnthropicProvider(HttpClient httpClient, string apiKey, string model = "claude-sonnet-4-20250514")
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _model = model;
    }

    public async Task<AIResponse> GenerateAsync(AIRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            return new AIResponse(string.Empty, false, "Anthropic API key not configured.");

        var url = "https://api.anthropic.com/v1/messages";

        var body = new
        {
            model = _model,
            max_tokens = request.MaxTokens,
            system = request.SystemPrompt,
            messages = new[]
            {
                new { role = "user", content = request.UserPrompt }
            }
        };

        try
        {
            var requestMsg = new HttpRequestMessage(HttpMethod.Post, url);
            requestMsg.Headers.Add("x-api-key", _apiKey);
            requestMsg.Headers.Add("anthropic-version", "2023-06-01");
            requestMsg.Content = JsonContent.Create(body);

            var response = await _httpClient.SendAsync(requestMsg, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                return new AIResponse(string.Empty, false, $"Anthropic API error ({response.StatusCode}): {responseText}");

            using var doc = JsonDocument.Parse(responseText);
            var text = doc.RootElement
                .GetProperty("content")[0]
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