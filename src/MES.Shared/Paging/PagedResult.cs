namespace MES.Shared.Paging;

public sealed record PageRequest(int Page = 1, int PageSize = 25, string? Search = null, bool IncludeInactive = true)
{
    public const int MaxPageSize = 500;
    public int SafePage => Page < 1 ? 1 : Page;
    public int SafePageSize => PageSize switch { < 1 => 25, > MaxPageSize => MaxPageSize, _ => PageSize };
    public int Skip => (SafePage - 1) * SafePageSize;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
