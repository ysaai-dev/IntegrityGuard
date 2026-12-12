namespace IntegrityGuard.Application.Models;

public sealed class RestoreRequest
{
    public required Guid MonitoredTargetId { get; init; }
    public required Guid BaselineId { get; init; }
    public IReadOnlyList<string> RelativePaths { get; init; } = [];
    public bool RestoreAll { get; init; }
    public bool RemoveAddedFiles { get; init; }
    public string RequestedBy { get; init; } = Environment.UserName;
    public string? Notes { get; init; }
}
