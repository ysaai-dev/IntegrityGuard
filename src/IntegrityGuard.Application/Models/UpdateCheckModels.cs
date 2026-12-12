using System.Text.Json.Serialization;

namespace IntegrityGuard.Application.Models;

public sealed class UpdateManifest
{
    [JsonPropertyName("latestVersion")]
    public required string LatestVersion { get; init; }

    [JsonPropertyName("downloadUrl")]
    public required string DownloadUrl { get; init; }

    [JsonPropertyName("sha256")]
    public string? Sha256 { get; init; }

    [JsonPropertyName("releaseNotesUrl")]
    public string? ReleaseNotesUrl { get; init; }

    [JsonPropertyName("minSupportedVersion")]
    public string? MinSupportedVersion { get; init; }
}

public sealed class UpdateCheckResult
{
    public required string InstalledVersion { get; init; }
    public string? LatestVersion { get; init; }
    public bool UpdateAvailable { get; init; }
    public bool IsBelowMinimumSupported { get; init; }
    public UpdateManifest? Manifest { get; init; }
    public string? UserMessage { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class UpdateDownloadResult
{
    public required string InstallerPath { get; init; }
    public required string ExpectedSha256 { get; init; }
}

public sealed class UpdateDownloadProgress
{
    public required string Message { get; init; }

    /// <summary>0–100 when the server reports a file size. Null while the size is unknown or the file is being checked.</summary>
    public double? Percent { get; init; }
}
