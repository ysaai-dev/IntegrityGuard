using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Last completed successful evidence per folder and scanner, including zero findings.</summary>
public static class CurrentSecurityFindings
{
    public const string Prefix="SecurityScan.LatestSuccess:";
    public sealed record Checkpoint(Guid TargetId,string Scanner,Guid ScanId,DateTime CheckedUtc);
    private static string Key(Guid target,string scanner)=>Prefix+target.ToString("N")+":"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(scanner.Trim().ToUpperInvariant())));
    public static async Task RecordAsync(IntegrityGuardDbContext db,Guid target,string scanner,Guid scan,DateTime checkedUtc,CancellationToken ct)
    {
        var key=Key(target,scanner);var row=await db.ApplicationSettings.FirstOrDefaultAsync(s=>s.Key==key,ct);
        if(row==null){row=new ApplicationSetting{Key=key};db.ApplicationSettings.Add(row);}
        row.Value=JsonSerializer.Serialize(new Checkpoint(target,scanner,scan,checkedUtc));row.UpdatedUtc=checkedUtc;
        // Caller saves this together with replacement finding rows, including an empty set.
    }
    public static async Task<IReadOnlyList<VulnerabilityFindingListItem>> ReadAsync(IntegrityGuardDbContext db,IReadOnlyList<VulnerabilityFindingListItem> history,CancellationToken ct,IReadOnlyCollection<Guid>? legacyScanIds=null)
    {
        var values=await db.ApplicationSettings.AsNoTracking().Where(s=>s.Key.StartsWith(Prefix)).Select(s=>s.Value).ToListAsync(ct);
        var checkpoints=new List<Checkpoint>();
        foreach(var value in values)
        {
            try{if(JsonSerializer.Deserialize<Checkpoint>(value) is {} checkpoint && checkpoint.TargetId!=Guid.Empty && checkpoint.ScanId!=Guid.Empty && !string.IsNullOrWhiteSpace(checkpoint.Scanner))checkpoints.Add(checkpoint);}
            catch(JsonException){ /* Unreadable metadata never clears known findings. */ }
        }
        var ids=checkpoints.Select(c=>c.ScanId).Distinct().ToArray();
        var scanTargets=await db.Scans.AsNoTracking().Where(s=>ids.Contains(s.Id))
            .Select(s=>new {s.Id,s.MonitoredTargetId}).ToListAsync(ct);
        var scopes=new Dictionary<(string Root,string Scanner),Guid>();
        var targets=await db.MonitoredTargets.AsNoTracking().Select(t=>new{t.Id,t.RootPath}).ToListAsync(ct);
        foreach(var point in checkpoints.OrderBy(c=>c.CheckedUtc))
        {
            var root=targets.FirstOrDefault(t=>t.Id==point.TargetId)?.RootPath;
            if(root!=null && scanTargets.Any(s=>s.Id==point.ScanId && s.MonitoredTargetId==point.TargetId))
                scopes[(Normalize(root),point.Scanner.Trim().ToUpperInvariant())]=point.ScanId;
        }
        return history.Where(f=>scopes.TryGetValue((Normalize(f.TargetRootPath),f.Scanner.Trim().ToUpperInvariant()),out var scan)
            ? f.ScanId==scan : legacyScanIds==null || legacyScanIds.Contains(f.ScanId)).ToList();
    }
    private static string Normalize(string root)=>root.Replace('\\','/').TrimEnd('/').ToUpperInvariant();
}
