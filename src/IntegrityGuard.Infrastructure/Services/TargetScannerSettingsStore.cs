using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class TargetScannerSettingsStore(IntegrityGuardDbContext db) : ITargetScannerSettingsStore
{
    private static string Key(Guid id) => "TargetScanners:" + id.ToString("N");
    public IReadOnlyList<string> Get(Guid targetId)
    {
        var key = Key(targetId);
        var json = db.ApplicationSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).SingleOrDefault();
        return json is null ? [] : JsonSerializer.Deserialize<List<string>>(json) ?? [];
    }

    public void Save(Guid targetId, IReadOnlyList<string> scanners)
    {
        if (!db.MonitoredTargets.Any(t => t.Id == targetId)) throw new InvalidOperationException("Monitored folder no longer exists.");
        var key = Key(targetId);
        var setting = db.ApplicationSettings.Find(key);
        if (setting is null) { setting = new ApplicationSetting { Key = key }; db.ApplicationSettings.Add(setting); }
        setting.Value = JsonSerializer.Serialize(scanners.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToList());
        setting.UpdatedUtc = DateTime.UtcNow;
        db.SaveChanges();
    }
}
