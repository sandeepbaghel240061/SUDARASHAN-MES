using MES.Shared.Paging;

namespace MES.API.Endpoints;

/// <summary>Query-string paging parameters shared by list endpoints.</summary>
public sealed record PageQuery(int? Page, int? PageSize, string? Search, bool? IncludeInactive)
{
    public PageRequest ToRequest() => new(Page ?? 1, PageSize ?? 25, Search, IncludeInactive ?? true);
}

public sealed record ActiveRequest(bool Active);
public sealed record ReasonRequest(string? Reason);
