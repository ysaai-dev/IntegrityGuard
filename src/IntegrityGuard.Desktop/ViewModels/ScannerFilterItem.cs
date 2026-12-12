namespace IntegrityGuard.Desktop.ViewModels;

public sealed class ScannerFilterItem
{
    public string? ScannerName { get; init; }
    public required string Display { get; init; }
}

public static class ScannerFilterBuilder
{
    public static IReadOnlyList<ScannerFilterItem> FromScannerNames(IEnumerable<string> scannerNames)
    {
        var list = new List<ScannerFilterItem>
        {
            new() { ScannerName = null, Display = "All scanners" }
        };

        foreach (var name in scannerNames
                     .Where(n => !string.IsNullOrWhiteSpace(n))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
        {
            list.Add(new ScannerFilterItem { ScannerName = name, Display = name });
        }

        return list;
    }
}
