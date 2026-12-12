using System.Text.Json;
using System.Text.Json.Nodes;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Scheduling;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class AgentScheduleStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public string DirectoryPath { get; }
    public string SchedulePath => Path.Combine(DirectoryPath, "agent-schedule.json");
    public string RunRequestPath => Path.Combine(DirectoryPath, "run-now.request");

    public AgentScheduleStore(string? directoryPath = null) => DirectoryPath = directoryPath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "IntegrityGuard", "Config");

    public AgentScheduleOptions Load() => !File.Exists(SchedulePath) ? new() :
        JsonNode.Parse(File.ReadAllText(SchedulePath))?["IntegrityGuard"]?["AgentSchedule"]?.Deserialize<AgentScheduleOptions>(JsonOptions)
        ?? throw new InvalidDataException("The saved Agent schedule is invalid.");

    public void Save(AgentScheduleOptions schedule)
    {
        if (!AgentSchedulePlanner.TryParseDailyRunTime(schedule.DailyRunTimeLocal, out var time, out var error))
            throw new ArgumentException(error);
        schedule.DailyRunTimeLocal = time.ToString("HH:mm");
        Directory.CreateDirectory(DirectoryPath);
        var root = File.Exists(SchedulePath) ? JsonNode.Parse(File.ReadAllText(SchedulePath)) as JsonObject
            ?? throw new InvalidDataException("The saved Agent configuration is invalid.") : new JsonObject();
        var settings = root["IntegrityGuard"] as JsonObject;
        if (settings is null) root["IntegrityGuard"] = settings = new JsonObject();
        var saved = settings["AgentSchedule"] as JsonObject ?? new JsonObject();
        var updates = JsonSerializer.SerializeToNode(schedule, JsonOptions)!.AsObject();
        foreach (var item in updates) saved[item.Key] = item.Value?.DeepClone();
        settings["AgentSchedule"] = saved.DeepClone();
        var temporary = SchedulePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, root.ToJsonString(JsonOptions));
            File.Move(temporary, SchedulePath, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public void RequestRun()
    {
        Directory.CreateDirectory(DirectoryPath);
        // One pending request at a time. The service consumes it before scanning.
        try { using var file = new FileStream(RunRequestPath, FileMode.CreateNew, FileAccess.Write); }
        catch (IOException) when (File.Exists(RunRequestPath)) { }
    }

    public bool TakeRunRequest()
    {
        if (!File.Exists(RunRequestPath)) return false;
        File.Delete(RunRequestPath);
        return true;
    }
}
