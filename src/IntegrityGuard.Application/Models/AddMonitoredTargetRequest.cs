namespace IntegrityGuard.Application.Models;

public sealed class AddMonitoredTargetRequest
{
    public required string Name { get; init; }
    public required string RootPath { get; init; }
    public bool StoreBaselineCopies { get; init; } = true;
    public IReadOnlyList<string> AdditionalExclusions { get; init; } = [];
    public bool UseDefaultExclusions { get; init; } = true;
    public Guid? FtpProfileId { get; init; }
    public string? FtpRemoteRootPath { get; init; }
}
