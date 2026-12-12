using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.IO.Compression;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class GitHubImportService(
    IExclusionService exclusionService,
    IPathSafetyService pathSafetyService,
    IOptions<IntegrityGuardOptions> options,
    HttpClient httpClient,
    ILogger<GitHubImportService> logger, ISourceProfileService? sourceProfiles = null) : IGitHubImportService, IDisposable
{
    public void Dispose() => httpClient.Dispose();

    private async Task<string?> GetTokenAsync(GitHubImportRequest request, CancellationToken ct)
    {
        if (!request.IsPrivate) return null;
        var token = request.AccessToken?.Trim();
        if (string.IsNullOrWhiteSpace(token) && request.CredentialProfileId is Guid id && sourceProfiles is not null)
            token = await sourceProfiles.GetGitHubAccessTokenAsync(id, ct);
        if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("Enter a GitHub token, or choose a private profile with a saved token.");
        if (token.Any(char.IsWhiteSpace)) throw new InvalidOperationException("GitHub token must not contain whitespace.");
        return token;
    }

    private static void CheckResponse(HttpResponseMessage response, bool authenticated)
    {
        if (response.IsSuccessStatusCode) return;
        throw new InvalidOperationException(response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "GitHub rejected the token. Check that it is correct and has not expired.",
            HttpStatusCode.Forbidden => "GitHub denied access or the API rate limit was reached. Check repository permissions, organization approval/SSO, and try again later.",
            HttpStatusCode.NotFound => authenticated
                ? "Repository or branch was not found, or the token cannot access it. Grant this token access to the selected repository with Contents: Read permission; check organization approval/SSO."
                : "Repository or branch was not found. For a private repository, select Private and provide a token with repository access.",
            _ => $"GitHub request failed (HTTP {(int)response.StatusCode})."
        });
    }

    private async Task<HttpResponseMessage> SendAsync(Uri uri, string? token, CancellationToken ct)
    {
        for (var redirects = 0; redirects < 4; redirects++)
        {
            if (uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo)
                || uri.Host is not ("api.github.com" or "codeload.github.com"))
                throw new InvalidOperationException("GitHub returned an unsupported download location.");
            using var message = new HttpRequestMessage(HttpMethod.Get, uri);
            message.Headers.UserAgent.ParseAdd("IntegrityGuard/1.0");
            if (uri.Host == "api.github.com")
            {
                message.Headers.Accept.ParseAdd("application/vnd.github+json");
                message.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
                if (token is not null) message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            HttpResponseMessage response;
            try { response = await httpClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct); }
            catch (HttpRequestException) { throw new InvalidOperationException("Could not reach GitHub. Check your connection, proxy, or firewall and try again."); }
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                var location = response.Headers.Location;
                response.Dispose();
                if (location is null) throw new InvalidOperationException("GitHub did not provide a download location.");
                uri = location.IsAbsoluteUri ? location : new Uri(uri, location);
                continue;
            }
            try { CheckResponse(response, token is not null); return response; }
            catch { response.Dispose(); throw; }
        }
        throw new InvalidOperationException("Too many GitHub download redirects.");
    }

    private async Task<string> ResolveCommitAsync(string owner, string repository, string branch, string? token, CancellationToken ct)
    {
        using var response = await SendAsync(new Uri($"https://api.github.com/repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repository)}/commits/{Uri.EscapeDataString(branch)}"), token, ct);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var sha = doc.RootElement.TryGetProperty("sha", out var value) ? value.GetString() : null;
        if (sha is null || sha.Length is not (40 or 64) || !sha.All(Uri.IsHexDigit))
            throw new InvalidOperationException("GitHub returned an invalid commit identifier.");
        return sha;
    }

    public async Task<string> TestConnectionAsync(GitHubImportRequest request, CancellationToken cancellationToken = default)
    {
        var (owner, repository) = GitHubUrlParser.ParseRepositoryUrl(request.RepositoryUrl);
        var token = await GetTokenAsync(request, cancellationToken);
        var branch = string.IsNullOrWhiteSpace(request.Branch) ? "main" : request.Branch.Trim();
        var sha = await ResolveCommitAsync(owner, repository, branch, token, cancellationToken);
        return $"Connected to {owner}/{repository}, {branch}. Commit {sha[..12]}.";
    }

    public async Task<GitHubImportResult> ImportAsync(
        GitHubImportRequest request,
        IProgress<GitHubImportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var (owner, repository) = GitHubUrlParser.ParseRepositoryUrl(request.RepositoryUrl);
        var branch = string.IsNullOrWhiteSpace(request.Branch) ? "main" : request.Branch.Trim();
        var localRoot = Path.GetFullPath(request.LocalRootPath);

        if (pathSafetyService.IsApplicationDataPath(localRoot, options.Value.DataDirectory))
        {
            throw new InvalidOperationException("Cannot import into the IntegrityGuard application data directory.");
        }

        var token = await GetTokenAsync(request, cancellationToken);
        var commit = await ResolveCommitAsync(owner, repository, branch, token, cancellationToken);
        Directory.CreateDirectory(localRoot);

        var downloadUrl = new Uri($"https://api.github.com/repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repository)}/zipball/{commit}");
        var tempRoot = Path.Combine(options.Value.TempDirectory, Guid.NewGuid().ToString("N"));
        var zipPath = Path.Combine(tempRoot, "repo.zip");
        Directory.CreateDirectory(tempRoot);

        try
        {
            progress?.Report(new GitHubImportProgress { Status = "Downloading from GitHub..." });

            using var response = await SendAsync(downloadUrl, token, cancellationToken);

            await using (var downloadStream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var fileStream = File.Create(zipPath))
            {
                await downloadStream.CopyToAsync(fileStream, cancellationToken);
            }

            progress?.Report(new GitHubImportProgress { Status = "Extracting files..." });

            var extractPath = Path.Combine(tempRoot, "extract");
            ZipFile.ExtractToDirectory(zipPath, extractPath);

            var extractedRoots = Directory.GetDirectories(extractPath);
            if (extractedRoots.Length != 1)
            {
                throw new InvalidOperationException("Unexpected GitHub archive layout.");
            }

            var sourceRoot = extractedRoots[0];
            var filesCopied = await CopyWithExclusionsAsync(
                sourceRoot,
                localRoot,
                request.DownloadExclusions,
                progress,
                cancellationToken);

            logger.LogInformation(
                "Imported GitHub repository {Owner}/{Repository} branch {Branch}, commit {Commit}, into {LocalRoot} ({FileCount} files).",
                owner,
                repository,
                branch,
                commit,
                localRoot,
                filesCopied);

            return new GitHubImportResult
            {
                LocalRootPath = localRoot,
                Owner = owner,
                Repository = repository,
                Branch = branch,
                CommitSha = commit,
                FilesCopied = filesCopied
            };
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to clean up temporary GitHub import directory {TempPath}", tempRoot);
            }
        }
    }

    private async Task<int> CopyWithExclusionsAsync(
        string sourceRoot,
        string destinationRoot,
        IReadOnlyList<string> exclusionPatterns,
        IProgress<GitHubImportProgress>? progress,
        CancellationToken cancellationToken)
    {
        var filesCopied = 0;
        var pendingDirs = new Stack<string>();
        pendingDirs.Push(sourceRoot);

        while (pendingDirs.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDir = pendingDirs.Pop();

            foreach (var directory in Directory.EnumerateDirectories(currentDir))
            {
                var relative = Path.GetRelativePath(sourceRoot, directory).Replace('\\', '/');
                if (!exclusionService.IsExcluded(relative, exclusionPatterns))
                {
                    pendingDirs.Push(directory);
                }
            }

            foreach (var file in Directory.EnumerateFiles(currentDir))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var relative = Path.GetRelativePath(sourceRoot, file).Replace('\\', '/');
                if (exclusionService.IsExcluded(relative, exclusionPatterns))
                {
                    continue;
                }

                var destinationPath = pathSafetyService.GetSafeFullPath(destinationRoot, relative);
                var destinationDirectory = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(destinationDirectory))
                {
                    Directory.CreateDirectory(destinationDirectory);
                }

                File.Copy(file, destinationPath, overwrite: true);
                filesCopied++;

                progress?.Report(new GitHubImportProgress
                {
                    Status = "Copying files...",
                    FilesCopied = filesCopied
                });

                await Task.Yield();
            }
        }

        return filesCopied;
    }
}
