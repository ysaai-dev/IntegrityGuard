using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class AuditLogQueryService(IntegrityGuardDbContext dbContext) : IAuditLogQueryService
{
    public async Task<IReadOnlyList<AuditLogEntryDto>> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        var max = query.MaxRows is > 0 and <= 5000 ? query.MaxRows : 5000;
        var rows = await BuildQuery(query).OrderByDescending(e => e.TimestampUtc).ThenByDescending(e => e.Id).Take(max).ToListAsync(cancellationToken);
        return CompleteContext(rows);
    }

    public async Task<PagedResult<AuditLogEntryDto>> QueryPageAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        var size = query.PageSize is > 0 and <= 500 ? query.PageSize : PaginationDefaults.GridPageSize;
        var filtered = BuildQuery(query);
        var count = await filtered.CountAsync(cancellationToken);
        var rows = await filtered.OrderByDescending(e => e.TimestampUtc).ThenByDescending(e => e.Id)
            .Skip(Math.Max(0, query.PageIndex) * size).Take(size).ToListAsync(cancellationToken);
        return new PagedResult<AuditLogEntryDto> { Items = CompleteContext(rows), TotalCount = count };
    }

    private IQueryable<AuditLogEntryDto> BuildQuery(AuditLogQuery query)
    {
        var events = dbContext.AuditEvents.AsNoTracking().AsQueryable();
        if (query.AgentOnly)
            events = events.Where(e => e.EntityType == "AgentJob" || e.EventType == AuditEventType.ScheduledScanBatchCompleted
                || (e.EntityType == "Scan" && dbContext.Scans.Any(s => s.Id == e.EntityId && s.TriggerSource == ScanTriggerSource.ScheduledAgent)));
        if (query.AgentJobId is Guid jobId)
        {
            events = events.Where(e => (e.EntityType == "AgentJob" && e.EntityId == jobId)
                || (e.EntityType == "Scan" && e.EntityId != null && dbContext.AuditEvents.Any(job =>
                    job.EntityType == "AgentJob" && job.EntityId == jobId && job.DetailsJson != null
                    && job.DetailsJson.ToLower().Contains(e.EntityId.Value.ToString().ToLower()))));
        }
        if (query.EventType is { } type) events = events.Where(e => e.EventType == type);

        // Resolve legacy scanner events through their scan and the Agent's completion record.
        // New scan-start records also retain job context while a job is still running.
        var contextual = events.Select(e => new AuditLogEntryDto
        {
            Id = e.Id, TimestampUtc = e.TimestampUtc, EventType = e.EventType,
            EntityType = e.EntityType, EntityId = e.EntityId, Message = e.Message, DetailsJson = e.DetailsJson,
            ExecutionSource = e.EventType != AuditEventType.ScannerExecuted ? ""
                : e.DetailsJson != null && e.DetailsJson.Contains("\"ExecutionSource\":\"ManualRerun\"") ? "ManualRerun"
                : e.DetailsJson != null && e.DetailsJson.Contains("\"ExecutionSource\":\"Agent\"") ? "Agent"
                : e.DetailsJson != null && e.DetailsJson.Contains("\"ExecutionSource\":\"ManualScan\"") ? "ManualScan"
                : dbContext.AuditEvents.Any(end => end.TimestampUtc < e.TimestampUtc && (
                    (end.EntityType == "AgentJob" && end.DetailsJson != null && e.EntityId != null
                        && end.DetailsJson.ToLower().Contains(e.EntityId.Value.ToString().ToLower()))
                    || (end.EntityType == "Scan" && end.EntityId == e.EntityId
                        && (end.EventType == AuditEventType.ScanCompleted || end.EventType == AuditEventType.ScanFailed)
                        && !dbContext.AuditEvents.Any(job => job.EntityType == "AgentJob" && job.DetailsJson != null && e.EntityId != null
                            && job.DetailsJson.ToLower().Contains(e.EntityId.Value.ToString().ToLower()))))) ? "ManualRerun"
                : dbContext.Scans.Any(s => s.Id == e.EntityId && s.TriggerSource == ScanTriggerSource.ScheduledAgent) ? "Agent" : "ManualScan",
            FolderName = dbContext.Scans.Where(s =>
                (e.EntityType == "Scan" && s.Id == e.EntityId)
                || (e.EntityType == "AgentJob" && e.DetailsJson != null && e.DetailsJson.ToLower().Contains(s.Id.ToString().ToLower())))
                .Select(s => s.MonitoredTarget!.Name).FirstOrDefault() ?? "",
            JobName = e.EntityType == "AgentJob" ? e.Message : dbContext.AuditEvents.Where(j =>
                e.EntityType == "Scan" && e.EntityId != null && j.EntityType == "AgentJob" && j.DetailsJson != null
                && j.DetailsJson.ToLower().Contains(e.EntityId.Value.ToString().ToLower()))
                .OrderByDescending(j => j.TimestampUtc).Select(j => j.Message).FirstOrDefault() ?? "",
            RelatedContextJson = dbContext.AuditEvents.Where(j => e.EntityType == "Scan" && e.EntityId != null
                && ((j.EntityType == "AgentJob" && j.DetailsJson != null && j.DetailsJson.ToLower().Contains(e.EntityId.Value.ToString().ToLower()))
                    || (j.EntityType == "Scan" && j.EntityId == e.EntityId && j.EventType == AuditEventType.ScanStarted)))
                .OrderByDescending(j => j.TimestampUtc).Select(j => j.DetailsJson).FirstOrDefault()
        });
        if (query.AgentOnly)
            contextual = contextual.Where(e => e.EventType != AuditEventType.ScannerExecuted || e.ExecutionSource == "Agent");
        if (!string.IsNullOrWhiteSpace(query.SearchText))
        {
            var term = query.SearchText.Trim().ToLowerInvariant();
            contextual = contextual.Where(e => e.Message.ToLower().Contains(term) || e.EntityType.ToLower().Contains(term)
                || e.FolderName.ToLower().Contains(term) || e.JobName.ToLower().Contains(term) || e.ExecutionSource.ToLower().Contains(term)
                || (e.DetailsJson != null && e.DetailsJson.ToLower().Contains(term))
                || (e.RelatedContextJson != null && e.RelatedContextJson.ToLower().Contains(term)));
        }
        return contextual;
    }

    private static IReadOnlyList<AuditLogEntryDto> CompleteContext(List<AuditLogEntryDto> rows)
    {
        foreach (var row in rows)
        {
            var job = row.JobName;
            if (job.StartsWith("Job '", StringComparison.Ordinal))
            {
                var end = job.LastIndexOf("': ", StringComparison.Ordinal);
                job = end >= 5 ? job[5..end] : job;
            }
            row.JobName = job;
            foreach (var json in new[] { row.RelatedContextJson, row.DetailsJson })
            {
                if (string.IsNullOrWhiteSpace(json)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.ValueKind != JsonValueKind.Object) continue;
                    foreach (var field in doc.RootElement.EnumerateObject())
                    {
                        if (field.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(field.Value.GetString())) continue;
                        if (field.Name.Equals("JobName", StringComparison.OrdinalIgnoreCase)) row.JobName = field.Value.GetString() ?? row.JobName;
                        if (field.Name.Equals("FolderName", StringComparison.OrdinalIgnoreCase) || field.Name.Equals("targetName", StringComparison.OrdinalIgnoreCase))
                            row.FolderName = field.Value.GetString() ?? row.FolderName;
                    }
                }
                catch (JsonException) { /* Older events may store plain text details. */ }
            }
        }
        return rows;
    }
}
