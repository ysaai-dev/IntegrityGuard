using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed class SeverityFilterItem
{
    public Severity? Severity { get; init; }

    public required string Display { get; init; }
}

public static class SeverityFilterBuilder
{
    private static readonly Severity[] DisplayOrder =
    [
        Severity.Critical,
        Severity.High,
        Severity.Medium,
        Severity.Low,
        Severity.Informational
    ];

    public static IReadOnlyList<SeverityFilterItem> FromSeverities(IEnumerable<Severity> severitiesPresent)
    {
        var present = severitiesPresent.ToHashSet();
        var list = new List<SeverityFilterItem>
        {
            new() { Severity = null, Display = "All severities" }
        };

        foreach (var severity in DisplayOrder.Where(present.Contains))
        {
            list.Add(new SeverityFilterItem { Severity = severity, Display = severity.ToString() });
        }

        return list;
    }
}
