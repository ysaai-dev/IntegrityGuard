using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public sealed class RestorableFileItem
{
    public required string RelativePath { get; init; }
    public long FileSize { get; init; }
    public bool HasBackupCopy { get; init; }
}

public sealed class RestoreFileComparisonItem
{
    public FileChangeType ChangeType { get; init; }
    public required string RelativePath { get; init; }
    public string? PreviousRelativePath { get; init; }
    public required string RestoreRelativePath { get; init; }
    public required string PathDisplay { get; init; }
    public long FileSize { get; init; }
    public bool HasBackupCopy { get; init; }
    public bool CanRestoreFromBaseline { get; init; }
    public bool RecommendSelect { get; init; }
    public string? BaselineHash { get; init; }
    public string? CurrentHash { get; init; }
    public long? BaselineSize { get; init; }
    public long? CurrentSize { get; init; }
}

public sealed class RestoreFolderComparisonResult
{
    public int AddedCount { get; init; }
    public int ModifiedCount { get; init; }
    public int DeletedCount { get; init; }
    public int RenamedCount { get; init; }
    public int PermissionChangedCount { get; init; }
    public int UnchangedCount { get; init; }

    public required IReadOnlyList<RestoreFileComparisonItem> Items { get; init; }

    public string SummaryLine =>
        $"+{AddedCount} ~{ModifiedCount} -{DeletedCount} rename {RenamedCount} perm {PermissionChangedCount} unchanged {UnchangedCount}";
}

public sealed class ScanChangeRestorePreview
{
    public required string TargetName { get; init; }
    public required IReadOnlyList<string> PlannedActions { get; init; }
}

public sealed class RestoreHistoryItem
{
    public Guid Id { get; init; }
    public required string TargetName { get; init; }
    public DateTime StartedUtc { get; init; }
    public DateTime? CompletedUtc { get; init; }
    public string StatusDisplay { get; init; } = string.Empty;
    public int FilesRequested { get; init; }
    public int FilesRestored { get; init; }
    public bool RemoveAddedFiles { get; init; }
}

public sealed class RestoreHistoryDetail
{
    public Guid Id { get; init; }

    public required string TargetName { get; init; }

    public required string TargetRootPath { get; init; }

    public required string BaselineDisplay { get; init; }

    public DateTime StartedUtc { get; init; }

    public DateTime? CompletedUtc { get; init; }

    public string StatusDisplay { get; init; } = string.Empty;

    public int FilesRequested { get; init; }

    public int FilesRestored { get; init; }

    public bool RemoveAddedFiles { get; init; }

    public string RequestedBy { get; init; } = string.Empty;

    public string? Notes { get; init; }

    public IReadOnlyList<RestoreHistoryFileDetail> Files { get; init; } = [];
}

public sealed class RestoreHistoryFileDetail
{
    public required string RelativePath { get; init; }

    public string StatusDisplay { get; init; } = string.Empty;

    public string? ErrorMessage { get; init; }
}
