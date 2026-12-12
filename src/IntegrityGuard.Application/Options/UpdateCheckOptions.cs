namespace IntegrityGuard.Application.Options;

public sealed class UpdateCheckOptions
{
    public const string SectionName = "IntegrityGuard:UpdateCheck";

    public bool Enabled { get; set; } = true;

    /// <summary>HTTPS URL to update.json (see docs/release/update.manifest.example.json).</summary>
    public string? UpdateManifestUrl { get; set; }

    public bool CheckOnStartup { get; set; }
}
