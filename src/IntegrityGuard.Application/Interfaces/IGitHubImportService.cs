using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IGitHubImportService
{
    Task<string> TestConnectionAsync(GitHubImportRequest request, CancellationToken cancellationToken = default);

    Task<GitHubImportResult> ImportAsync(
        GitHubImportRequest request,
        IProgress<GitHubImportProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
