namespace IntegrityGuard.Domain.Entities;

public class GitHubSourceProfile
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RepositoryUrl { get; set; } = string.Empty;
    public bool IsPrivate { get; set; }
    public string? ProtectedAccessToken { get; set; }
    public string Branch { get; set; } = "main";
    public string DownloadExclusions { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    public DateTime? UpdatedUtc { get; set; }

    public ICollection<MonitoredTarget> MonitoredTargets { get; set; } = [];
}
