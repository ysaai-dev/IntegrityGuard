namespace IntegrityGuard.Domain.Entities;

public class FtpConnectionProfile
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 21;
    public string Username { get; set; } = string.Empty;
    public string ProtectedPassword { get; set; } = string.Empty;
    public bool UsePassive { get; set; } = true;
    public bool UseFtps { get; set; }
    public string DownloadExclusions { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    public DateTime? UpdatedUtc { get; set; }

    public ICollection<MonitoredTarget> MonitoredTargets { get; set; } = [];
}
