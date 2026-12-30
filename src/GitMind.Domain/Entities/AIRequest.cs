namespace GitMind.Domain.Entities;

public record AIRequest(
    string SystemPrompt,
    string UserPrompt,
    int MaxTokens = 1024,
    double Temperature = 0.7
);

public record AIResponse(
    string Content,
    bool Success,
    string? Error = null
);