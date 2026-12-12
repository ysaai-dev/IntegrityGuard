using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed partial class MonitoredTargetItemViewModel : ObservableObject
{
    private bool _scheduleNotificationSuppressed;

    public MonitoredTargetItemViewModel(MonitoredTarget target, bool hasActiveBaseline, DateTime? lastScanUtc)
    {
        Id = target.Id;
        Name = target.Name;
        RootPath = target.RootPath;
        IsEnabled = target.IsEnabled;
        LastBaselineUtc = target.LastBaselineUtc;
        LastScanUtc = lastScanUtc ?? target.LastScanUtc;
        HasActiveBaseline = hasActiveBaseline;
        StoreBaselineCopies = target.StoreBaselineCopies;
        Status = IsEnabled ? "Enabled" : "Disabled";

        _scheduleNotificationSuppressed = true;
        IncludeInScheduledScans = target.IncludeInScheduledScans;
        _scheduleNotificationSuppressed = false;
    }

    public IReadOnlyList<string> SelectedScanners { get; set; } = [];
    public string ScannersDisplay => SelectedScanners.Count == 0 ? "None selected" : string.Join(", ", SelectedScanners);
    public void RefreshScannersDisplay() => OnPropertyChanged(nameof(ScannersDisplay));

    public Guid Id { get; }
    public string Name { get; }
    public string RootPath { get; }
    public bool IsEnabled { get; }
    public DateTime? LastBaselineUtc { get; }
    public DateTime? LastScanUtc { get; }
    public bool HasActiveBaseline { get; }
    public bool BaselineReviewRecommended { get; init; }
    public bool StoreBaselineCopies { get; }
    public string Status { get; }

    [ObservableProperty]
    private bool _includeInScheduledScans;

    public event Action<MonitoredTargetItemViewModel>? ScheduleInclusionChanged;

    partial void OnIncludeInScheduledScansChanged(bool value)
    {
        if (!_scheduleNotificationSuppressed)
        {
            ScheduleInclusionChanged?.Invoke(this);
        }
    }

    public string BaselineDisplay => (LastBaselineUtc?.ToLocalTime().ToString("g") ?? "None") + (BaselineReviewRecommended ? " (review recommended)" : "");
    public string LastScanDisplay => LastScanUtc?.ToLocalTime().ToString("g") ?? "Never";
}
