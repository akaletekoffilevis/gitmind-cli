using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GitMind.Application.Abstractions;
using GitMind.Domain.Interfaces;
using GitMind.Shared.Results;

namespace GitMind.Infrastructure.GitHub;

public class GitHubPRService : IGitHubPRService
{
    private readonly HttpClient _httpClient;
    private readonly IGitRepositoryDetector _detector;
    private readonly IGitRemoteService _remoteService;

    public GitHubPRService(HttpClient httpClient, IGitRepositoryDetector detector, IGitRemoteService remoteService)
    {
        _httpClient = httpClient;
        _detector = detector;
        _remoteService = remoteService;
    }

    private string? GetGitHubToken()
    {
        // Check env var first
        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
        if (!string.IsNullOrEmpty(token)) return token;

        // Check .gitmind config
        var configFile = Path.Combine(Directory.GetCurrentDirectory(), ".gitmind");
        if (File.Exists(configFile))
        {
            try
            {
                var json = File.ReadAllText(configFile);
                var node = JsonNode.Parse(json);
                token = node?["github"]?["token"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(token)) return token;
            }
            catch { }
        }

        return null;
    }

    private async Task<(string Owner, string Repo)?> GetOwnerRepoAsync(CancellationToken ct)
    {
        var info = await _detector.DetectAsync(Directory.GetCurrentDirectory(), ct);
        if (info is null) return null;

        var remotes = await _remoteService.ListAsync(ct);
        var origin = remotes.FirstOrDefault(r => r.Name == "origin");
        if (origin is null) return null;

        var url = origin.FetchUrl;
        // Parse GitHub URL: https://github.com/owner/repo.git or git@github.com:owner/repo.git
        var match = Regex.Match(url, @"github\.com[:/](.+?)/(.+?)(?:\.git)?$");
        if (!match.Success) return null;

        return (match.Groups[1].Value, match.Groups[2].Value.Replace(".git", ""));
    }

    public async Task<Result<string>> CreatePullRequestAsync(
        string title, string body, string head, string baseBranch,
        CancellationToken cancellationToken = default)
    {
        var token = GetGitHubToken();
        if (string.IsNullOrEmpty(token))
            return Result<string>.Failure("GitHub token not configured. Run 'gitmind config set github.token <token>' or set GITHUB_TOKEN env var.");

        var ownerRepo = await GetOwnerRepoAsync(cancellationToken);
        if (ownerRepo is null)
            return Result<string>.Failure("Could not detect GitHub repository. Ensure 'origin' remote points to GitHub.");

        var (owner, repo) = ownerRepo.Value;

        var url = $"https://api.github.com/repos/{owner}/{repo}/pulls";
        var payload = new { title, body, head, @base = baseBranch };

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("Authorization", $"Bearer {token}");
            request.Headers.Add("Accept", "application/vnd.github+json");
            request.Headers.Add("User-Agent", "GitMind-CLI");
            request.Content = JsonContent.Create(payload);

            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                return Result<string>.Failure($"GitHub API error ({response.StatusCode}): {responseText}");

            using var doc = JsonDocument.Parse(responseText);
            var prUrl = doc.RootElement.GetProperty("html_url").GetString();
            var prNumber = doc.RootElement.GetProperty("number").GetInt32();

            return Result<string>.Success($"PR #{prNumber} created: {prUrl}");
        }
        catch (Exception ex)
        {
            return Result<string>.Failure($"Error creating PR: {ex.Message}");
        }
    }

    public async Task<Result<string>> GetRepositoryInfoAsync(CancellationToken cancellationToken = default)
    {
        var ownerRepo = await GetOwnerRepoAsync(cancellationToken);
        if (ownerRepo is null)
            return Result<string>.Failure("Could not detect GitHub repository.");

        var (owner, repo) = ownerRepo.Value;
        return Result<string>.Success($"{owner}/{repo}");
    }
}