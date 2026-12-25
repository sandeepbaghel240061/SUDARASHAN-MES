namespace MES.Reporting;

/// <summary>The kind of value a report field holds. It decides which filter operators and aggregates are allowed.</summary>
public enum ReportFieldType
{
    Text = 1,
    Number = 2,
    Date = 3,
    Boolean = 4,
}

public enum ReportFilterOperator
{
    Equals = 1,
    NotEquals = 2,
    Contains = 3,
    StartsWith = 4,
    GreaterThan = 5,
    GreaterThanOrEqual = 6,
    LessThan = 7,
    LessThanOrEqual = 8,
    IsEmpty = 9,
    IsNotEmpty = 10,
}

public enum ReportAggregateFunction
{
    Count = 1,
    Sum = 2,
    Average = 3,
    Minimum = 4,
    Maximum = 5,
}

/// <summary>One field a dataset offers to reports.</summary>
public sealed record ReportFieldInfo(string Key, string Label, ReportFieldType Type);

/// <summary>What the report designer shows about a dataset.</summary>
public sealed record ReportDatasetInfo(
    string Key,
    string Title,
    string Description,
    string DateFieldKey,
    IReadOnlyList<ReportFieldInfo> Fields);

public sealed record ReportFilter(string Field, ReportFilterOperator Operator, string? Value);

/// <summary>An aggregate over the rows of each group. Count needs no field.</summary>
public sealed record ReportAggregate(ReportAggregateFunction Function, string? Field);

/// <summary>
/// What a report shows. Without grouping the report lists rows with the chosen columns. With grouping it lists one
/// row per group with the group fields and the aggregates.
/// </summary>
public sealed record ReportSpecification(
    string DatasetKey,
    IReadOnlyList<string> Columns,
    IReadOnlyList<ReportFilter> Filters,
    string? SortField,
    bool SortDescending,
    IReadOnlyList<string> GroupBy,
    IReadOnlyList<ReportAggregate> Aggregates,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int MaximumRows = ReportLimits.DefaultRows)
{
    /// <summary>
    /// A request that leaves out a list ("columns", "filters" and so on) deserializes it as null.
    /// This returns the same specification with an empty list in those places.
    /// </summary>
    public ReportSpecification WithEmptyListsInsteadOfNull()
    {
        return this with
        {
            Columns = Columns ?? Array.Empty<string>(),
            Filters = Filters ?? Array.Empty<ReportFilter>(),
            GroupBy = GroupBy ?? Array.Empty<string>(),
            Aggregates = Aggregates ?? Array.Empty<ReportAggregate>()
        };
    }
}

/// <summary>Row limits of reports (configuration section "Reporting"). The constants are the defaults.</summary>
public sealed class ReportingOptions
{
    public const string Section = "Reporting";

    /// <summary>Rows shown when a report does not say how many it wants.</summary>
    public int DefaultRows { get; set; } = ReportLimits.DefaultRows;

    /// <summary>The most rows a report can read and return.</summary>
    public int MaximumRows { get; set; } = ReportLimits.MaximumRows;
}

public static class ReportLimits
{
    public const int DefaultRows = 5000;
    public const int MaximumRows = 20000;
}

public sealed record ReportColumn(string Key, string Label, ReportFieldType Type);

public sealed record ReportResult(
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    int MatchedRowCount,
    bool IsTruncated,
    DateTimeOffset GeneratedAtUtc);

/// <summary>A saved report as the API shows it.</summary>
public sealed record ReportDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string DatasetKey,
    ReportSpecification Specification,
    bool IsShared,
    string Owner,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ModifiedAtUtc);

public sealed record ReportDefinitionRequest(
    string Code,
    string Name,
    string? Description,
    ReportSpecification Specification,
    bool IsShared);

/// <summary>The report specification is wrong (unknown field, operator that does not fit, unreadable value).</summary>
public sealed class ReportSpecificationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
