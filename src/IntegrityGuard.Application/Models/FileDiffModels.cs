using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public enum FileDiffContentKind
{
    Text,
    Binary,
    Unavailable
}

public enum FileDiffLineType
{
    Unchanged,
    Inserted,
    Deleted,
    Modified
}

public sealed class FileDiffLine
{
    public int? OldLineNumber { get; set; }
    public int? NewLineNumber { get; set; }
    public FileDiffLineType LineType { get; set; }
    public string Text { get; set; } = string.Empty;
}

public sealed class FileDiffResult
{
    public Guid FileChangeId { get; init; }
    public bool IsRecordedScanDiff { get; init; }
    public required string TargetName { get; init; }
    public required string RelativePath { get; init; }
    public string? PreviousRelativePath { get; init; }
    public FileChangeType ChangeType { get; init; }
    public FileDiffContentKind ContentKind { get; init; }
    public string? BaselineHash { get; init; }
    public string? CurrentHash { get; init; }
    public string? Message { get; init; }
    public required IReadOnlyList<FileDiffLine> Lines { get; init; }
    public required IReadOnlyList<int> ChangeAnchorIndices { get; init; }
}
