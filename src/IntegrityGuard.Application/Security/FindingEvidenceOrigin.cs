namespace IntegrityGuard.Application.Security;

public static class FindingEvidenceOrigin
{
    // Compatibility filter only: never register, run or display this removed scanner.
    public const string RemovedSampleScannerName = "Demo (sample findings)";
    public static bool IsRemovedSample(string? scanner) => string.Equals(scanner?.Trim(),RemovedSampleScannerName,StringComparison.OrdinalIgnoreCase);
    public static bool IncludeInResults(string scanner,string? selectedScanner) => !IsRemovedSample(scanner) && (selectedScanner==null || string.Equals(scanner,selectedScanner,StringComparison.OrdinalIgnoreCase));
    public const string CurrentFileNotice = "The description and recommendations belong to the recorded finding. The file content below is read from disk now and may differ from the version that was scanned.";
}
