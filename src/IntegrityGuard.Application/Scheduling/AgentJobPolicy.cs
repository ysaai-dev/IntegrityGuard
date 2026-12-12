using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Scheduling;

public static class AgentJobPolicy
{
    public static bool SameFolder(AgentJob first, AgentJob second) => first.TargetId == second.TargetId
        || (!string.IsNullOrWhiteSpace(first.FolderPath) && !string.IsNullOrWhiteSpace(second.FolderPath)
            && string.Equals(Normalize(first.FolderPath), Normalize(second.FolderPath), StringComparison.OrdinalIgnoreCase));

    private static string Normalize(string path) => path.Replace('/', '\\').TrimEnd('\\');

    public static bool HasConflict(AgentJob job, IEnumerable<AgentJob> jobs) => jobs.Any(other => other.Id != job.Id && SameFolder(job, other));

    public static void ValidateChanges(IReadOnlyList<AgentJob> proposed, IReadOnlyList<AgentJob> existing)
    {
        foreach (var job in proposed)
        {
            if (!HasConflict(job, proposed)) continue;
            // Retain old conflicts so users can remove them one at a time. New conflicts are rejected.
            var previous = existing.FirstOrDefault(j => j.Id == job.Id);
            if (previous is null || !SameFolder(previous, job)
                || proposed.Any(other => other.Id != job.Id && SameFolder(job, other)
                    && !existing.Any(old => old.Id == other.Id && SameFolder(previous, old))))
                throw new ArgumentException($"'{job.FolderName}' already has a job. Edit the existing job instead.");
        }
    }
}
