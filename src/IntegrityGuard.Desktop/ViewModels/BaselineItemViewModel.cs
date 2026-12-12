using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed partial class BaselineItemViewModel : ObservableObject
{
    public BaselineItemViewModel(BaselineListItem item)
    {
        Id = item.Id;
        MonitoredTargetId = item.MonitoredTargetId;
        TargetName = item.TargetName;
        CreatedUtc = item.CreatedUtc;
        Description = item.Description;
        FileCount = item.FileCount;
        TotalBytes = item.TotalBytes;
        ManifestHash = item.ManifestHash;
        IsActive = item.IsActive;
        HasFileCopies = item.HasFileCopies;
    }

    public Guid Id { get; }
    public Guid MonitoredTargetId { get; }
    public string TargetName { get; }
    public DateTime CreatedUtc { get; }
    public string Description { get; }
    public int FileCount { get; }
    public long TotalBytes { get; }
    public string ManifestHash { get; }
    public bool IsActive { get; }
    public bool HasFileCopies { get; }

    public string CreatedDisplay => CreatedUtc.ToLocalTime().ToString("g");
    public string SizeDisplay => FormatBytes(TotalBytes);
    public string ActiveDisplay => IsActive ? "Yes" : "No";
    public string FileCopiesDisplay => HasFileCopies ? "Yes" : "No";
    public string ShortManifestHash => ManifestHash.Length > 16 ? ManifestHash[..16] + "..." : ManifestHash;

    private static string FormatBytes(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.##} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.##} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):0.##} GB"
    };
}
