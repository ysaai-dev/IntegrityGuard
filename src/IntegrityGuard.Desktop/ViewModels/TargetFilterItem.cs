namespace IntegrityGuard.Desktop.ViewModels;

public sealed class TargetFilterItem
{
    public Guid? TargetId { get; init; }
    public required string Display { get; init; }
}

public static class TargetFilterBuilder
{
    public static IReadOnlyList<TargetFilterItem> FromTargetNames(
        IEnumerable<(Guid TargetId, string TargetName)> targets)
    {
        var list = new List<TargetFilterItem>
        {
            new() { TargetId = null, Display = "All targets" }
        };

        foreach (var group in targets
                     .GroupBy(t => t.TargetId)
                     .OrderBy(g => g.First().TargetName, StringComparer.OrdinalIgnoreCase))
        {
            list.Add(new TargetFilterItem
            {
                TargetId = group.Key,
                Display = group.First().TargetName
            });
        }

        return list;
    }
}
