using System.Text.RegularExpressions;

namespace IntegrityGuard.Application.Services;

public static partial class GitHubUrlParser
{
    [GeneratedRegex(
        @"^https?://(?:www\.)?github\.com/(?<owner>[\w.-]+)/(?<repo>[\w.-]+?)(?:\.git)?/?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RepositoryUrlRegex();

    public static (string Owner, string Repository) ParseRepositoryUrl(string repositoryUrl)
    {
        if (string.IsNullOrWhiteSpace(repositoryUrl))
        {
            throw new ArgumentException("Enter a GitHub repository URL.");
        }

        var match = RepositoryUrlRegex().Match(repositoryUrl.Trim());
        if (!match.Success)
        {
            throw new ArgumentException("Use a URL like https://github.com/owner/repository");
        }

        return (match.Groups["owner"].Value, match.Groups["repo"].Value);
    }

    public static string BuildArchiveDownloadUrl(string owner, string repository, string branch)
    {
        var safeBranch = string.IsNullOrWhiteSpace(branch) ? "main" : branch.Trim();
        return $"https://github.com/{owner}/{repository}/archive/refs/heads/{Uri.EscapeDataString(safeBranch)}.zip";
    }
}
