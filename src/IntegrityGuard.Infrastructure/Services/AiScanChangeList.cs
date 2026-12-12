using System.Text.Json;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record AiScanChange(string Path, string? PreviousPath, string Type, string Review,
    long? BaselineBytes, long? RecordedBytes);

/// <summary>Bounded whole records; no source contents, absolute roots or hashes.</summary>
public static class AiScanChangeList
{
    public const int MaxRows = 20;
    public const int MaxCharacters = 6000;
    public static string Build(IReadOnlyList<AiScanChange> changes)
    {
        var rows = new List<AiScanChange>();
        foreach (var change in changes.Take(MaxRows))
        {
            var next = change with { Path = Bound(change.Path), PreviousPath = change.PreviousPath == null ? null : Bound(change.PreviousPath),
                Type = Bound(change.Type), Review = Bound(change.Review) };
            rows.Add(next);
            if (Format().Length > MaxCharacters) { rows.RemoveAt(rows.Count - 1); break; }
        }
        return Format();
        string Format() => $"Recorded file changes: {rows.Count} of {changes.Count} included; {changes.Count - rows.Count} omitted. Paths may be shortened. Metadata only; no code or diff content.\n"
            + JsonSerializer.Serialize(rows);
    }
    private static string Bound(string value) => value.Length <= 240 ? value : value[..239] + "…";
}
