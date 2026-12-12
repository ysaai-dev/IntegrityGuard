namespace IntegrityGuard.Application.Models;

public sealed class FileScanResult
{
    public FileMetadataSnapshot? Metadata { get; init; }
    public FileScanError? Error { get; init; }
    public bool IsSuccess => Error is null && Metadata is not null;
}

public sealed class FileScanError
{
    public required string RelativePath { get; init; }
    public required string ErrorCode { get; init; }
    public required string Message { get; init; }
}

public sealed class FileScanProgress
{
    public int FilesDiscovered { get; init; }
    public int FilesProcessed { get; init; }
    public string? CurrentFile { get; init; }
}
