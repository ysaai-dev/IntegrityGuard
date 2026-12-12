using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.Helpers;

public static class ScanTriggerSourceDisplay
{
    public static string Get(ScanTriggerSource source) =>
        source switch
        {
            ScanTriggerSource.ScheduledAgent => "Agent",
            _ => "Manual"
        };
}
