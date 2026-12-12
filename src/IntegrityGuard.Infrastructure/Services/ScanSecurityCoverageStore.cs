using System.Text.Json;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

internal static class ScanSecurityCoverageStore
{
    private const string Prefix = "ScanSecurityCoverage:";
    public static async Task SaveAsync(IntegrityGuardDbContext db, Guid scanId, ScanSecurityCoverage coverage,
        CancellationToken ct = default)
    {
        var key = Prefix + scanId.ToString("N");
        var setting = await db.ApplicationSettings.FindAsync([key], ct);
        if (setting is null)
        {
            setting = new ApplicationSetting { Key = key };
            db.ApplicationSettings.Add(setting);
        }
        setting.Value = JsonSerializer.Serialize(coverage);
        setting.UpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public static async Task<Dictionary<Guid, ScanSecurityCoverage>> ReadAsync(IntegrityGuardDbContext db, CancellationToken ct)
    {
        var rows = await db.ApplicationSettings.AsNoTracking().Where(s => s.Key.StartsWith(Prefix)).ToListAsync(ct);
        var result = new Dictionary<Guid, ScanSecurityCoverage>();
        foreach (var row in rows)
        {
            if (!Guid.TryParse(row.Key[Prefix.Length..], out var id)) continue;
            try
            {
                var coverage = JsonSerializer.Deserialize<ScanSecurityCoverage>(row.Value);
                result[id] = coverage?.Scanners is null ? new() : coverage;
            }
            catch (JsonException) { result[id] = new(); }
        }
        return result;
    }
}
