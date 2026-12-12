using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.ViewModels.Pages;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed class FileChangeItemViewModel
{
    public FileChangeItemViewModel(FileChangeListItem item, string? targetName = null)
    {
        Id = item.Id;
        IsReviewed = item.IsReviewed;
        TargetName = targetName ?? string.Empty;
        ChangeType = item.ChangeType;
        RelativePath = item.RelativePath;
        PreviousRelativePath = item.PreviousRelativePath;
        BaselineHash = item.BaselineHash;
        CurrentHash = item.CurrentHash;
        BaselineSize = item.BaselineSize;
        CurrentSize = item.CurrentSize;
    }

    public Guid Id { get; }
    public bool IsReviewed { get; }
    public string ReviewStatus => IsReviewed ? "Expected" : "Needs review";
    public string ReviewActionLabel => IsReviewed ? "Needs review" : "Mark as expected";
    public string ReviewActionIcon => "pack://application:,,,/Assets/" + (IsReviewed ? "clear_selection.svg" : "ok.svg");
    public string ReviewActionHelp => IsReviewed ? "This change is marked expected. Click to require review again. The baseline stays unchanged." : "Mark this change as reviewed and legitimate. Does not modify files or accept a baseline.";
    public string TargetName { get; }
    public FileChangeType ChangeType { get; }
    public string RelativePath { get; }
    public string? PreviousRelativePath { get; }
    public string? BaselineHash { get; }
    public string? CurrentHash { get; }
    public long? BaselineSize { get; }
    public long? CurrentSize { get; }

    public string ChangeTypeDisplay => DashboardViewModel.GetChangeTypeDisplay(ChangeType);

    public string PathDisplay => ChangeType == FileChangeType.Renamed && !string.IsNullOrEmpty(PreviousRelativePath)
        ? $"{PreviousRelativePath} → {RelativePath}"
        : RelativePath;
}
