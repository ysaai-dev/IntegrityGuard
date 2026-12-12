namespace IntegrityGuard.Scanner.Trivy;

/// <summary>Which arguments work for the installed Trivy executable (varies by version).</summary>
public sealed class TrivyCliCapabilities
{
    public required string ExecutablePath { get; init; }

    public required string FilesystemSubcommand { get; init; }

    public required TrivyDatabaseUpdateMode DatabaseUpdateMode { get; init; }

    public IReadOnlyList<string> BuildDatabaseUpdateArguments() =>
        DatabaseUpdateMode switch
        {
            TrivyDatabaseUpdateMode.DbUpdateSubcommand => ["db", "update"],
            TrivyDatabaseUpdateMode.ImageDownloadDbOnly => ["image", "--download-db-only"],
            _ => throw new InvalidOperationException("This Trivy build does not support manual database updates.")
        };
}

public enum TrivyDatabaseUpdateMode
{
    None,
    DbUpdateSubcommand,
    ImageDownloadDbOnly
}
