using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

public sealed class AuditLogQuery
{
    public bool AgentOnly { get; init; }

    public Guid? AgentJobId { get; init; }

    public AuditEventType? EventType { get; init; }

    public string? SearchText { get; init; }

    /// <summary>Export / snapshot cap (not used with <see cref="PageSize"/> paging).</summary>
    public int MaxRows { get; init; } = 5000;

    public int PageIndex { get; init; }

    public int PageSize { get; init; } = PaginationDefaults.GridPageSize;
}

public sealed class AuditLogEntryDto
{
    public Guid Id { get; init; }

    public DateTime TimestampUtc { get; init; }

    public AuditEventType EventType { get; init; }

    public string EntityType { get; init; } = string.Empty;

    public Guid? EntityId { get; init; }

    public string ExecutionSource { get; init; } = string.Empty;
    public string FolderName { get; set; } = string.Empty;
    public string JobName { get; set; } = string.Empty;
    public string? RelatedContextJson { get; init; }

    public string Message { get; init; } = string.Empty;

    public string? DetailsJson { get; init; }
}
