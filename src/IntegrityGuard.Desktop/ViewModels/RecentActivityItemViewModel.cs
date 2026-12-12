using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.ViewModels.Pages;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed class RecentActivityItemViewModel
{
    public RecentActivityItemViewModel(RecentActivityItem item)
    {
        TargetName = item.TargetName;
        FilePath = item.FilePath;
        ChangeType = item.ChangeType;
        TimestampUtc = item.TimestampUtc;
    }

    public string TargetName { get; }
    public string FilePath { get; }
    public FileChangeType ChangeType { get; }
    public DateTime TimestampUtc { get; }

    public string ChangeTypeDisplay => DashboardViewModel.GetChangeTypeDisplay(ChangeType);

    public string WhenDisplay => TimestampUtc.ToLocalTime().ToString("g");
}
