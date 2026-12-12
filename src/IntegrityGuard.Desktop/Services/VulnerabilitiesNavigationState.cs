using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.Services;

public sealed class VulnerabilitiesNavigationState
{
    public Severity? PendingSeverityFilter { get; set; }
    public Guid? PendingScanTargetId { get; set; }

    public Severity? TakePendingSeverityFilter()
    {
        var severity = PendingSeverityFilter;
        PendingSeverityFilter = null;
        return severity;
    }
}
