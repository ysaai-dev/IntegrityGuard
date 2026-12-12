namespace IntegrityGuard.Application.Models;

public sealed class ScannerStatusItem
{
    public required string Name { get; init; }
    public bool IsInstalled { get; init; }
    public string? Version { get; init; }
    public string? ExecutablePath { get; init; }
    public string? StatusMessage { get; init; }
}
