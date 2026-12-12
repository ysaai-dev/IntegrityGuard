namespace IntegrityGuard.Application.Models;

public static class PaginationDefaults
{
    public const int GridPageSize = 10;

    public static readonly int[] GridPageSizeOptions = [GridPageSize, 20, 25, 50, 100, 200];
}

public sealed class PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    public int TotalCount { get; init; }
}
