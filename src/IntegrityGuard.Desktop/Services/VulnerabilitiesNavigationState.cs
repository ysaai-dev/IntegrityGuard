using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.Services;

public sealed class VulnerabilitiesNavigationState
{
    private static readonly TimeSpan ScannerStatusLifetime = TimeSpan.FromMinutes(1);
    private Task<IReadOnlyList<ScannerStatusItem>>? _scannerStatusRefresh;
    private DateTimeOffset _scannerStatusesCheckedAt;

    public Severity? PendingSeverityFilter { get; set; }
    public Guid? PendingScanTargetId { get; set; }
    public IReadOnlyList<ScannerStatusItem>? LastScannerStatuses { get; private set; }

    public bool ScannerStatusesNeedRefresh => LastScannerStatuses is null
        || DateTimeOffset.UtcNow - _scannerStatusesCheckedAt >= ScannerStatusLifetime;

    public Task<IReadOnlyList<ScannerStatusItem>> RefreshScannerStatusesAsync(ISecurityScannerDiscoveryService discovery)
    {
        if (_scannerStatusRefresh is { IsCompleted: false }) return _scannerStatusRefresh;
        return _scannerStatusRefresh = LoadScannerStatusesAsync(discovery);
    }

    private async Task<IReadOnlyList<ScannerStatusItem>> LoadScannerStatusesAsync(ISecurityScannerDiscoveryService discovery)
    {
        var statuses = await discovery.GetScannerStatusesAsync();
        LastScannerStatuses = statuses;
        _scannerStatusesCheckedAt = DateTimeOffset.UtcNow;
        return statuses;
    }

    public Severity? TakePendingSeverityFilter()
    {
        var severity = PendingSeverityFilter;
        PendingSeverityFilter = null;
        return severity;
    }
}
