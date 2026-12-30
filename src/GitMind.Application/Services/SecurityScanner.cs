using System.Text.RegularExpressions;
using GitMind.Shared.Results;

namespace GitMind.Application.Services;

public class SecurityScanner
{
    private static readonly (string Name, Regex Pattern)[] SecretPatterns = new[]
    {
        ("AWS Access Key", new Regex(@"AKIA[0-9A-Z]{16}", RegexOptions.Compiled)),
        ("AWS Secret Key", new Regex(@"[0-9a-zA-Z/+]{40}", RegexOptions.Compiled)),
        ("GitHub Token", new Regex(@"gh[ps]_[A-Za-z0-9_]{36,}", RegexOptions.Compiled)),
        ("Generic API Key", new Regex(@"(?i)(api[_-]?key|apikey)\s*[:=]\s*['""]?[A-Za-z0-9_\-]{20,}", RegexOptions.Compiled)),
        ("Generic Secret", new Regex(@"(?i)(secret|password|passwd|pwd)\s*[:=]\s*['""]?[^\s'""]{8,}", RegexOptions.Compiled)),
        ("Private Key", new Regex(@"-----BEGIN (RSA |EC |DSA |OPENSSH )?PRIVATE KEY-----", RegexOptions.Compiled)),
        ("JWT Token", new Regex(@"eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}", RegexOptions.Compiled)),
        ("Slack Token", new Regex(@"xox[bpors]-[A-Za-z0-9-]{10,}", RegexOptions.Compiled)),
        ("Google API Key", new Regex(@"AIza[0-9A-Za-z_-]{35}", RegexOptions.Compiled)),
        ("Stripe Key", new Regex(@"sk_live_[0-9a-zA-Z]{24,}", RegexOptions.Compiled)),
    };

    private static readonly string[] SensitiveFilePatterns = new[]
    {
        ".env", ".env.local", ".env.production", ".env.development",
        "*.pem", "*.key", "*.p12", "*.pfx", "*.jks",
        "credentials.json", "service-account*.json",
        "*.secret", "*.secrets"
    };

    private static readonly long MaxFileSizeBytes = 10 * 1024 * 1024; // 10MB

    public record ScanResult(
        List<string> SensitiveFiles,
        List<(string File, string SecretType, string Match)> Secrets,
        List<string> LargeFiles,
        bool IsSafe
    );

    public ScanResult Scan(IEnumerable<string> filePaths, string rootPath)
    {
        var sensitiveFiles = new List<string>();
        var secrets = new List<(string, string, string)>();
        var largeFiles = new List<string>();

        foreach (var file in filePaths)
        {
            var fullPath = Path.Combine(rootPath, file);
            if (!File.Exists(fullPath)) continue;

            // Check sensitive file patterns
            var fileName = Path.GetFileName(file);
            foreach (var pattern in SensitiveFilePatterns)
            {
                if (MatchesPattern(fileName, pattern))
                {
                    sensitiveFiles.Add(file);
                    break;
                }
            }

            // Check file size
            var fileInfo = new FileInfo(fullPath);
            if (fileInfo.Length > MaxFileSizeBytes)
                largeFiles.Add($"{file} ({fileInfo.Length / 1024 / 1024}MB)");

            // Scan content for secrets (skip binary files)
            try
            {
                var content = File.ReadAllText(fullPath);
                foreach (var (name, pattern) in SecretPatterns)
                {
                    var matches = pattern.Matches(content);
                    foreach (Match match in matches)
                    {
                        secrets.Add((file, name, match.Value[..Math.Min(20, match.Value.Length)] + "..."));
                    }
                }
            }
            catch
            {
                // Skip binary or unreadable files
            }
        }

        var isSafe = sensitiveFiles.Count == 0 && secrets.Count == 0 && largeFiles.Count == 0;
        return new ScanResult(sensitiveFiles, secrets, largeFiles, isSafe);
    }

    private static bool MatchesPattern(string fileName, string pattern)
    {
        if (pattern.StartsWith("*."))
        {
            return fileName.EndsWith(pattern[1..], StringComparison.OrdinalIgnoreCase);
        }
        return fileName.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }
}