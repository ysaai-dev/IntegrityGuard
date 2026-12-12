using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface ISourceProfileService
{
    Task<IReadOnlyList<FtpProfileListItem>> GetFtpProfilesAsync(CancellationToken cancellationToken = default);
    Task<FtpProfileDetails?> GetFtpProfileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FtpProfileDetails> SaveFtpProfileAsync(SaveFtpProfileRequest request, CancellationToken cancellationToken = default);
    Task DeleteFtpProfileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FtpConnectionSettings> GetFtpConnectionSettingsAsync(Guid profileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GitHubProfileListItem>> GetGitHubProfilesAsync(CancellationToken cancellationToken = default);
    Task<GitHubProfileDetails?> GetGitHubProfileAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GitHubProfileDetails> SaveGitHubProfileAsync(SaveGitHubProfileRequest request, CancellationToken cancellationToken = default);
    Task<string?> GetGitHubAccessTokenAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteGitHubProfileAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MonitoredTargetSourceLinks?> GetTargetSourceLinksAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default);
    Task UpdateTargetSourceLinksAsync(UpdateMonitoredTargetSourceLinksRequest request, CancellationToken cancellationToken = default);
    Task<ResolvedFtpSiteContext?> ResolveFtpForTargetAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default);
    Task<ResolvedGitHubSiteContext?> ResolveGitHubForTargetAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default);
}
