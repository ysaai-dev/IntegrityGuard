using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Scheduling;

public static class AgentJobPlanner
{
    public static void Validate(AgentJob job)
    {
        if (job.Id == Guid.Empty || job.TargetId == Guid.Empty || string.IsNullOrWhiteSpace(job.Name))
            throw new ArgumentException("A job needs a name and monitored folder.");
        if (job.Source is not ("Local files" or "FTP download"))
            throw new ArgumentException("Only Local files and FTP download are currently supported.");
        if (job.EmailNotification) throw new ArgumentException("Email notifications are not available yet.");
        if (job.Schedule is not ("Daily" or "Weekdays" or "Every N hours")) throw new ArgumentException("Unknown schedule.");
        if (job.Schedule == "Every N hours")
        {
            if (job.IntervalHours is < 1 or > 168) throw new ArgumentException("Interval must be 1–168 hours.");
        }
        else if (!AgentSchedulePlanner.TryParseDailyRunTime(job.Time, out _, out var error)) throw new ArgumentException(error);
    }

    public static DateTimeOffset Next(AgentJob job, DateTimeOffset now)
    {
        Validate(job);
        if (job.Schedule == "Every N hours") return now.AddHours(job.IntervalHours);
        AgentSchedulePlanner.TryParseDailyRunTime(job.Time, out var time, out _);
        var next = AgentSchedulePlanner.GetNextRun(now, time);
        while (job.Schedule == "Weekdays" && next.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            next = AgentSchedulePlanner.GetNextRun(next, time);
        return next;
    }
}
