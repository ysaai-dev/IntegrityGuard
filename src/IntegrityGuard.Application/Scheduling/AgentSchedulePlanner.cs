namespace IntegrityGuard.Application.Scheduling;

public static class AgentSchedulePlanner
{
    public static bool TryParseDailyRunTime(string? dailyRunTimeLocal, out TimeOnly runTime, out string? error)
    {
        runTime = default;
        error = null;

        if (string.IsNullOrWhiteSpace(dailyRunTimeLocal))
        {
            error = "Daily run time is required (HH:mm).";
            return false;
        }

        if (!TimeOnly.TryParse(dailyRunTimeLocal.Trim(), out runTime))
        {
            error = $"Daily run time '{dailyRunTimeLocal}' is not valid. Use HH:mm (24-hour).";
            return false;
        }

        return true;
    }

    public static DateTimeOffset GetNextRun(DateTimeOffset from, TimeOnly dailyRunTimeLocal)
    {
        var local = from.ToLocalTime();
        var candidate = local.Date + dailyRunTimeLocal.ToTimeSpan();
        var nextLocal = candidate > local.DateTime
            ? candidate
            : candidate.AddDays(1);

        return new DateTimeOffset(nextLocal, TimeZoneInfo.Local.GetUtcOffset(nextLocal));
    }

    public static TimeSpan GetDelayUntilNextRun(DateTimeOffset from, TimeOnly dailyRunTimeLocal)
    {
        var next = GetNextRun(from, dailyRunTimeLocal);
        var delay = next - from;
        return delay <= TimeSpan.Zero ? TimeSpan.FromMinutes(1) : delay;
    }
}
