using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class ExclusionPattern
{
    public Guid Id { get; set; }
    public Guid MonitoredTargetId { get; set; }
    public ExclusionType Type { get; set; }
    public string Pattern { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public bool IsDefault { get; set; }

    public MonitoredTarget? MonitoredTarget { get; set; }
}
