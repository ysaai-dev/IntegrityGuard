namespace IntegrityGuard.Application.Interfaces;

public sealed record LocalAiModelOption(string Name, string Label, long ApproximateBytes, string Description)
{
    public string Details => $"{Description} · Approximately {ApproximateBytes / 1_000_000_000d:0.0} GB · Apache-2.0";
    public string LicenseUrl => "https://www.apache.org/licenses/LICENSE-2.0";
}

public static class LocalAiModelCatalog
{
    public static LocalAiModelOption PreferredOption(string? savedName, IEnumerable<string> installedNames)
    {
        var installed = installedNames.ToHashSet(StringComparer.Ordinal);
        return Options.FirstOrDefault(x => x.Name == savedName && installed.Contains(x.Name))
            ?? Options.FirstOrDefault(x => installed.Contains(x.Name)) ?? Options[0];
    }

    public static IReadOnlyList<LocalAiModelOption> Options { get; } = Array.AsReadOnly(new[]
    {
        new LocalAiModelOption("qwen3:1.7b", "Qwen3 1.7B — smaller download", 1_400_000_000, "Smaller candidate for initial testing"),
        new LocalAiModelOption("qwen3:4b", "Qwen3 4B — larger model", 2_500_000_000, "Larger candidate; uses more memory"),
        new LocalAiModelOption("qwen3:4b-q4_K_M", "Qwen3 4B — original switchable variant", 2_600_000_000,
            "Alternative performance candidate; verify available modes after refresh. Code proposals remain untested and require review")
    });
}

public sealed record LocalAiModelProgress(string Message, long CompletedBytes, long TotalBytes)
{
    public double Percent => TotalBytes > 0 ? Math.Clamp(CompletedBytes * 100d / TotalBytes, 0, 100) : 0;
}
public sealed record LocalAiModelSelection(string Name, string Digest);

public sealed record LocalAiModelCapabilities(bool? Fast, bool? Deep)
{
    public static LocalAiModelCapabilities Unknown { get; } = new(null, null);
    public bool CanRequestFast => Fast == true;
    public string Summary => $"Fast: {(Fast == true ? "advertised" : Fast == false ? "unavailable" : "not verified")} · Deep Analysis: {Describe(Deep)}";
    private static string Describe(bool? value) => value switch { true => "supported", false => "unavailable", _ => "not verified" };
}

public interface ILocalAiModelService
{
    Task<string> GetExecutionAsync(LocalAiModelSelection selection, CancellationToken cancellationToken)
        => Task.FromResult("Unknown");
    Task<LocalAiModelCapabilities> GetCapabilitiesAsync(string model, CancellationToken cancellationToken)
        => Task.FromResult(LocalAiModelCapabilities.Unknown);
    Task PullAsync(string model, IProgress<LocalAiModelProgress> progress, CancellationToken cancellationToken);
    Task RemoveAsync(string model, CancellationToken cancellationToken);
    Task<LocalAiModelSelection> SelectAsync(string model, CancellationToken cancellationToken);
    Task<LocalAiModelSelection?> GetSelectionAsync(CancellationToken cancellationToken);
}
