using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Infrastructure.Data;
using IntegrityGuard.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using System.Security.Principal;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class SourceProfileService(
    IntegrityGuardDbContext dbContext,
    ISecretProtector secretProtector) : ISourceProfileService
{
    public async Task<IReadOnlyList<FtpProfileListItem>> GetFtpProfilesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.FtpConnectionProfiles
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new FtpProfileListItem
            {
                Id = p.Id,
                Name = p.Name,
                Host = p.Host,
                Port = p.Port,
                Username = p.Username,
                UsePassive = p.UsePassive,
                UseFtps = p.UseFtps,
                LinkedSiteCount = p.MonitoredTargets.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<FtpProfileDetails?> GetFtpProfileAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.FtpConnectionProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return profile is null ? null : MapFtpDetails(profile);
    }

    public async Task<FtpProfileDetails> SaveFtpProfileAsync(SaveFtpProfileRequest request, CancellationToken cancellationToken = default)
    {
        FtpConnectionProfile profile;
        if (request.Id.HasValue)
        {
            profile = await dbContext.FtpConnectionProfiles
                .FirstOrDefaultAsync(p => p.Id == request.Id.Value, cancellationToken)
                ?? throw new KeyNotFoundException("FTP profile not found.");
            profile.UpdatedUtc = DateTime.UtcNow;
        }
        else
        {
            profile = new FtpConnectionProfile
            {
                Id = Guid.NewGuid(),
                CreatedUtc = DateTime.UtcNow
            };
            dbContext.FtpConnectionProfiles.Add(profile);
        }

        profile.Name = request.Name.Trim();
        profile.Host = request.Host.Trim();
        profile.Port = request.Port;
        profile.Username = request.Username.Trim();
        profile.UsePassive = request.UsePassive;
        profile.UseFtps = request.UseFtps;
        profile.DownloadExclusions = JoinLines(request.DownloadExclusions);

        if (!string.IsNullOrEmpty(request.Password))
        {
            profile.ProtectedPassword = secretProtector.Protect(request.Password);
        }
        else if (string.IsNullOrEmpty(profile.ProtectedPassword) && !request.Id.HasValue)
        {
            throw new InvalidOperationException("Password is required for a new FTP profile.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapFtpDetails(profile);
    }

    public async Task DeleteFtpProfileAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.FtpConnectionProfiles
            .Include(p => p.MonitoredTargets)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("FTP profile not found.");

        foreach (var target in profile.MonitoredTargets)
        {
            target.FtpProfileId = null;
        }

        dbContext.FtpConnectionProfiles.Remove(profile);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<FtpConnectionSettings> GetFtpConnectionSettingsAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.FtpConnectionProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken)
            ?? throw new KeyNotFoundException("FTP profile not found.");

        return ToConnectionSettings(profile);
    }

    public async Task<IReadOnlyList<GitHubProfileListItem>> GetGitHubProfilesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.GitHubSourceProfiles
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new GitHubProfileListItem
            {
                Id = p.Id,
                Name = p.Name,
                RepositoryUrl = p.RepositoryUrl,
                Branch = p.Branch,
                LinkedSiteCount = p.MonitoredTargets.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<GitHubProfileDetails?> GetGitHubProfileAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.GitHubSourceProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return profile is null ? null : MapGitHubDetails(profile);
    }

    public async Task<GitHubProfileDetails> SaveGitHubProfileAsync(SaveGitHubProfileRequest request, CancellationToken cancellationToken = default)
    {
        IntegrityGuard.Application.Services.GitHubUrlParser.ParseRepositoryUrl(request.RepositoryUrl);
        string? replacementToken = null;
        if (request.IsPrivate && !string.IsNullOrWhiteSpace(request.AccessToken))
        {
            if (request.AccessToken.Trim().Any(char.IsWhiteSpace)) throw new ArgumentException("GitHub token must not contain whitespace.");
            replacementToken = secretProtector.Protect(request.AccessToken.Trim());
        }
        if (request.IsPrivate && !request.Id.HasValue && replacementToken is null)
            throw new ArgumentException("Enter a GitHub token for this private repository.");
        GitHubSourceProfile profile;
        if (request.Id.HasValue)
        {
            profile = await dbContext.GitHubSourceProfiles
                .FirstOrDefaultAsync(p => p.Id == request.Id.Value, cancellationToken)
                ?? throw new KeyNotFoundException("GitHub profile not found.");
            profile.UpdatedUtc = DateTime.UtcNow;
        }
        else
        {
            profile = new GitHubSourceProfile
            {
                Id = Guid.NewGuid(),
                CreatedUtc = DateTime.UtcNow
            };
            dbContext.GitHubSourceProfiles.Add(profile);
        }

        var savedToken = profile.ProtectedAccessToken;
        if (request.IsPrivate)
        {
            if (replacementToken is not null) savedToken = replacementToken;
            if (string.IsNullOrWhiteSpace(savedToken)) throw new ArgumentException("Enter a GitHub token for this private repository.");
        }
        profile.IsPrivate = request.IsPrivate;
        profile.ProtectedAccessToken = request.IsPrivate ? savedToken : null;
        profile.Name = request.Name.Trim();
        profile.RepositoryUrl = request.RepositoryUrl.Trim();
        profile.Branch = string.IsNullOrWhiteSpace(request.Branch) ? "main" : request.Branch.Trim();
        profile.DownloadExclusions = JoinLines(request.DownloadExclusions);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapGitHubDetails(profile);
    }

    public async Task<string?> GetGitHubAccessTokenAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.GitHubSourceProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("GitHub profile not found.");
        if (!profile.IsPrivate || string.IsNullOrWhiteSpace(profile.ProtectedAccessToken)) return null;
        try { return secretProtector.Unprotect(profile.ProtectedAccessToken); }
        catch (System.Security.Cryptography.CryptographicException)
        { throw new InvalidOperationException("The saved GitHub token cannot be read by this Windows account. Edit the profile and enter a token again."); }
    }

    public async Task DeleteGitHubProfileAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.GitHubSourceProfiles
            .Include(p => p.MonitoredTargets)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("GitHub profile not found.");

        foreach (var target in profile.MonitoredTargets)
        {
            target.GitHubProfileId = null;
        }

        dbContext.GitHubSourceProfiles.Remove(profile);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<MonitoredTargetSourceLinks?> GetTargetSourceLinksAsync(
        Guid monitoredTargetId,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .AsNoTracking()
            .Include(t => t.FtpProfile)
            .Include(t => t.GitHubProfile)
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken);

        if (target is null)
        {
            return null;
        }

        return new MonitoredTargetSourceLinks
        {
            MonitoredTargetId = target.Id,
            FtpProfileId = target.FtpProfileId,
            FtpRemoteRootPath = target.FtpRemoteRootPath,
            GitHubProfileId = target.GitHubProfileId,
            FtpProfileName = target.FtpProfile?.Name,
            GitHubProfileName = target.GitHubProfile?.Name
        };
    }

    public async Task UpdateTargetSourceLinksAsync(
        UpdateMonitoredTargetSourceLinksRequest request,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .FirstOrDefaultAsync(t => t.Id == request.MonitoredTargetId, cancellationToken)
            ?? throw new KeyNotFoundException("Monitored folder not found.");

        if (request.FtpProfileId.HasValue)
        {
            var exists = await dbContext.FtpConnectionProfiles
                .AnyAsync(p => p.Id == request.FtpProfileId.Value, cancellationToken);
            if (!exists)
            {
                throw new KeyNotFoundException("FTP profile not found.");
            }
        }

        if (request.GitHubProfileId.HasValue)
        {
            var exists = await dbContext.GitHubSourceProfiles
                .AnyAsync(p => p.Id == request.GitHubProfileId.Value, cancellationToken);
            if (!exists)
            {
                throw new KeyNotFoundException("GitHub profile not found.");
            }
        }

        target.FtpProfileId = request.FtpProfileId;
        target.FtpRemoteRootPath = string.IsNullOrWhiteSpace(request.FtpRemoteRootPath)
            ? null
            : request.FtpRemoteRootPath.Trim();
        target.GitHubProfileId = request.GitHubProfileId;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ResolvedFtpSiteContext?> ResolveFtpForTargetAsync(
        Guid monitoredTargetId,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .AsNoTracking()
            .Include(t => t.FtpProfile)
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken);

        if (target?.FtpProfile is null)
        {
            return null;
        }

        return new ResolvedFtpSiteContext
        {
            ProfileId = target.FtpProfileId,
            ProfileName = target.FtpProfile.Name,
            Connection = ToConnectionSettings(target.FtpProfile),
            RemoteRootPath = target.FtpRemoteRootPath,
            DownloadExclusions = SplitLines(target.FtpProfile.DownloadExclusions)
        };
    }

    public async Task<ResolvedGitHubSiteContext?> ResolveGitHubForTargetAsync(
        Guid monitoredTargetId,
        CancellationToken cancellationToken = default)
    {
        var target = await dbContext.MonitoredTargets
            .AsNoTracking()
            .Include(t => t.GitHubProfile)
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken);

        if (target?.GitHubProfile is null)
        {
            return null;
        }

        return new ResolvedGitHubSiteContext
        {
            ProfileId = target.GitHubProfileId,
            ProfileName = target.GitHubProfile.Name,
            RepositoryUrl = target.GitHubProfile.RepositoryUrl,
            Branch = target.GitHubProfile.Branch,
            DownloadExclusions = SplitLines(target.GitHubProfile.DownloadExclusions)
        };
    }

    private FtpConnectionSettings ToConnectionSettings(FtpConnectionProfile profile) =>
        new()
        {
            Host = profile.Host,
            Port = profile.Port,
            Username = profile.Username,
            Password = ReadFtpPassword(profile),
            UsePassive = profile.UsePassive,
            UseFtps = profile.UseFtps
        };

    private string ReadFtpPassword(FtpConnectionProfile profile)
    {
        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (identity.IsSystem) return AgentFtpCredentialStore.Read(profile);
        }
        return secretProtector.Unprotect(profile.ProtectedPassword);
    }

    private static FtpProfileDetails MapFtpDetails(FtpConnectionProfile profile) =>
        new()
        {
            Id = profile.Id,
            Name = profile.Name,
            Host = profile.Host,
            Port = profile.Port,
            Username = profile.Username,
            HasStoredPassword = !string.IsNullOrEmpty(profile.ProtectedPassword),
            AgentCredentialBinding = AgentFtpCredentialStore.Binding(profile),
            UsePassive = profile.UsePassive,
            UseFtps = profile.UseFtps,
            DownloadExclusions = SplitLines(profile.DownloadExclusions)
        };

    private static GitHubProfileDetails MapGitHubDetails(GitHubSourceProfile profile) =>
        new()
        {
            Id = profile.Id,
            IsPrivate = profile.IsPrivate,
            HasAccessToken = !string.IsNullOrWhiteSpace(profile.ProtectedAccessToken),
            Name = profile.Name,
            RepositoryUrl = profile.RepositoryUrl,
            Branch = profile.Branch,
            DownloadExclusions = SplitLines(profile.DownloadExclusions)
        };

    private static string JoinLines(IReadOnlyList<string> lines) =>
        string.Join('\n', lines.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()));

    private static List<string> SplitLines(string text) =>
        text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
