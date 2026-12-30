using System.Net.Http.Json;
using System.Text.Json;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class UpdateService
{
    private readonly HttpClient _httpClient;
    private const string GitHubReleasesUrl = "https://api.github.com/repos/gitmind/gitmind-cli/releases/latest";

    public UpdateService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<Result<(string LatestVersion, string DownloadUrl, bool IsNewer)>> CheckForUpdatesAsync(
        string currentVersion, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, GitHubReleasesUrl);
            request.Headers.Add("Accept", "application/vnd.github+json");
            request.Headers.Add("User-Agent", "GitMind-CLI");

            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return Result<(string, string, bool)>.Failure($"Failed to check updates: {response.StatusCode}");

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);

            var latestVersion = doc.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v') ?? currentVersion;
            var downloadUrl = doc.RootElement.GetProperty("html_url").GetString() ?? "";

            var isNewer = CompareVersions(latestVersion, currentVersion) > 0;

            return Result<(string, string, bool)>.Success((latestVersion, downloadUrl, isNewer));
        }
        catch (Exception ex)
        {
            return Result<(string, string, bool)>.Failure($"Update check failed: {ex.Message}");
        }
    }

    private static int CompareVersions(string v1, string v2)
    {
        var parts1 = v1.Split('.').Select(p => int.TryParse(p, out var n) ? n : 0).ToArray();
        var parts2 = v2.Split('.').Select(p => int.TryParse(p, out var n) ? n : 0).ToArray();

        for (int i = 0; i < Math.Max(parts1.Length, parts2.Length); i++)
        {
            var p1 = i < parts1.Length ? parts1[i] : 0;
            var p2 = i < parts2.Length ? parts2[i] : 0;
            if (p1 != p2) return p1.CompareTo(p2);
        }
        return 0;
    }
}