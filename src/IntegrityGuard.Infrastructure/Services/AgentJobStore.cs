using System.Text.Json;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Scheduling;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class AgentJobStore(string directory)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public string JobsPath => Path.Combine(directory, "jobs.json");
    public bool EngineAvailable => File.Exists(Path.Combine(directory, "job-engine-v1.ready"));
    public void MarkEngineAvailable() { Directory.CreateDirectory(directory); File.WriteAllText(Path.Combine(directory, "job-engine-v1.ready"), "1"); }
    public bool Exists => File.Exists(JobsPath);
    private string StatePath(Guid id) => Path.Combine(directory, "JobState", id.ToString("N") + ".json");
    private string RequestPath(Guid id) => Path.Combine(directory, "JobRequests", id.ToString("N") + ".request");
    public List<AgentJob> Load()
    {
        var jobs = Exists ? JsonSerializer.Deserialize<List<AgentJob>>(File.ReadAllText(JobsPath), Json) ?? [] : [];
        // Repair only the known generated name from the first jobs preview.
        foreach (var job in jobs)
            if (job.Name == "Daily scan \u00e2\u20ac\u201d " + job.FolderName)
                job.Name = "Daily scan - " + job.FolderName;
        // Normalize retired test schedules on read as Desktop may not have write access to shared settings.
        // The next authorized save persists this migration; the Agent never executes the retired interval.
        foreach (var job in jobs.Where(j => j.Schedule == "Every 5 minutes (testing)"))
        {
            job.Enabled = false;
            job.Schedule = "Daily";
            job.Time = "02:00";
            job.ScheduleReviewRequired = true;
        }
        return jobs;
    }
    public void Save(List<AgentJob> jobs)
    {
        foreach (var job in jobs) AgentJobPlanner.Validate(job);
        if (jobs.Select(j => j.Id).Distinct().Count() != jobs.Count) throw new ArgumentException("Duplicate job ID.");
        AgentJobPolicy.ValidateChanges(jobs, Load());
        // The current worker exclusively executes jobs; retain the former schedule as migration history.
        Write(JobsPath, jobs);
    }
    public void Initialize(List<AgentJob> jobs)
    {
        Directory.CreateDirectory(directory);
        var temporary = JobsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(jobs, Json));
            try { File.Move(temporary, JobsPath, false); }
            catch (IOException) when (Exists) { }
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
    public AgentJobState? State(Guid id) => File.Exists(StatePath(id)) ? JsonSerializer.Deserialize<AgentJobState>(File.ReadAllText(StatePath(id)), Json) : null;
    public void SaveState(Guid id, AgentJobState state) => Write(StatePath(id), state);
    public void Request(Guid id)
    {
        var jobs = Load();
        var job = jobs.FirstOrDefault(j => j.Id == id) ?? throw new ArgumentException("Save the job before running it.");
        if (AgentJobPolicy.HasConflict(job, jobs)) throw new ArgumentException("This folder has duplicate jobs. Remove the extra job before running it.");
        Directory.CreateDirectory(Path.GetDirectoryName(RequestPath(id))!);
        try { using var file = new FileStream(RequestPath(id), FileMode.CreateNew, FileAccess.Write); }
        catch (IOException) when (File.Exists(RequestPath(id))) { }
    }
    public bool TakeRequest(Guid id)
    {
        if (!File.Exists(RequestPath(id))) return false;
        File.Delete(RequestPath(id)); return true;
    }
    private static void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temporary, JsonSerializer.Serialize(value, Json)); File.Move(temporary, path, true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
