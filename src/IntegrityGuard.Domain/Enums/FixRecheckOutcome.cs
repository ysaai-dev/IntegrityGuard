namespace IntegrityGuard.Domain.Enums;

public enum FixRecheckOutcome
{
    ScannerDidNotRun = 1,
    ScannerFailed = 2,
    Cancelled = 3,
    StillDetected = 4,
    FindingNotDetected = 5,
    CouldNotConfirm = 6
}
