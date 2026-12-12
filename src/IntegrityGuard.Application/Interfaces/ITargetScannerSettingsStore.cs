namespace IntegrityGuard.Application.Interfaces;

/// <summary>Scanner selections shared by Desktop and Agent for each monitored folder.</summary>
public interface ITargetScannerSettingsStore
{
    IReadOnlyList<string> Get(Guid targetId);
    void Save(Guid targetId, IReadOnlyList<string> scanners);
}
