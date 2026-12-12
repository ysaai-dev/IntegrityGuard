namespace IntegrityGuard.Application.Models;

public sealed record LocalAiModel(string Name, long SizeBytes, string Digest)
{
    public string DownloadSize => $"{SizeBytes / 1_000_000_000d:0.0} GB";
}

public sealed record LocalAiRuntimeStatus(bool IsAvailable, string Message, string? Version,
    IReadOnlyList<LocalAiModel> Models);

public sealed record LocalAiHardwareStatus(int LogicalProcessors, string Architecture,
    long? TotalMemoryBytes, long? AvailableMemoryBytes, long? FreeDiskBytes);
