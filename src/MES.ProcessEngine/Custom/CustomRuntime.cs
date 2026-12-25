using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using Microsoft.EntityFrameworkCore;

namespace MES.ProcessEngine.Custom;

/// <summary>
/// Runs published custom tables and functions. It has no permission checks of its own: the callers decide who may
/// use it (the item service checks permissions; a custom operation runs inside a released process).
/// </summary>
internal sealed class CustomRuntime(IApplicationDbContext dbContext)
{
    /// <summary>Filtering and uniqueness checks read at most this many rows of one table.</summary>
    public const int MaximumScannedRows = 5000;

    public async Task<CustomDefinition> LoadPublishedAsync(CustomKind kind, string code, CancellationToken cancellationToken)
    {
        var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
        var definition = await dbContext.CustomDefinitions
            .FirstOrDefaultAsync(candidate => candidate.Kind == kind && candidate.Code == normalizedCode, cancellationToken)
            ?? throw new NotFoundException($"Custom {kind.ToString().ToLowerInvariant()}", code ?? string.Empty);
        if (definition.PublishedJson is null)
        {
            throw new DomainException($"Custom {kind.ToString().ToLowerInvariant()} {definition.Code} has not been published yet.");
        }
        if (!definition.IsActive)
        {
            throw new DomainException($"Custom {kind.ToString().ToLowerInvariant()} {definition.Code} is switched off.");
        }
        return definition;
    }

    public CustomTableBody TableBody(CustomDefinition table) => CustomJson.Read<CustomTableBody>(table.PublishedJson!);

    // ---- table rows -----------------------------------------------------------------------------

    public async Task<CustomTableRow> InsertRowAsync(
        CustomDefinition table,
        IReadOnlyDictionary<string, object?> givenValues,
        CancellationToken cancellationToken)
    {
        var body = TableBody(table);
        var values = CustomValidation.ConvertRow(body, givenValues, applyDefaults: true);
        await CheckUniqueAsync(table, body, values, null, cancellationToken);
        var row = new CustomTableRow(table.Id, ProcessVariables.ToJson(values));
        dbContext.CustomTableRows.Add(row);
        return row;
    }

    public async Task UpdateRowAsync(
        CustomDefinition table,
        CustomTableRow row,
        IReadOnlyDictionary<string, object?> changedValues,
        CancellationToken cancellationToken)
    {
        var body = TableBody(table);
        var merged = ProcessVariables.FromJson(row.DataJson);
        foreach (var (name, value) in changedValues)
        {
            merged[name] = value;
        }
        var values = CustomValidation.ConvertRow(body, merged, applyDefaults: false);
        await CheckUniqueAsync(table, body, values, row.Id, cancellationToken);
        row.Change(ProcessVariables.ToJson(values));
    }

    /// <summary>Rows whose values equal the filter (text comparison, not case-sensitive); at most <see cref="MaximumScannedRows"/> rows are read.</summary>
    public async Task<List<CustomTableRow>> FindRowsAsync(
        CustomDefinition table,
        IReadOnlyDictionary<string, object?> filter,
        CancellationToken cancellationToken)
    {
        var body = TableBody(table);
        foreach (var columnName in filter.Keys)
        {
            if (!body.Columns.Any(column => string.Equals(column.Name, columnName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DomainException($"The table has no column '{columnName}'.");
            }
        }
        var rows = await dbContext.CustomTableRows
            .Where(row => row.CustomTableId == table.Id)
            .OrderBy(row => row.CreatedAtUtc)
            .Take(MaximumScannedRows)
            .ToListAsync(cancellationToken);
        if (filter.Count == 0)
        {
            return rows;
        }
        return rows.Where(row => RowMatches(row, filter)).ToList();
    }

    public static bool RowMatches(CustomTableRow row, IReadOnlyDictionary<string, object?> filter)
    {
        var values = ProcessVariables.FromJson(row.DataJson);
        foreach (var (columnName, expected) in filter)
        {
            values.TryGetValue(columnName, out var actual);
            if (!MES.Domain.ProcessEngine.Expressions.ExpressionValues.AreEqual(actual, expected))
            {
                return false;
            }
        }
        return true;
    }

    private async Task CheckUniqueAsync(
        CustomDefinition table,
        CustomTableBody body,
        IReadOnlyDictionary<string, object?> values,
        Guid? ignoredRowId,
        CancellationToken cancellationToken)
    {
        var uniqueColumns = body.Columns.Where(column => column.IsUnique && values.GetValueOrDefault(column.Name) is not null).ToList();
        if (uniqueColumns.Count == 0)
        {
            return;
        }
        var rows = await dbContext.CustomTableRows
            .AsNoTracking()
            .Where(row => row.CustomTableId == table.Id)
            .Take(MaximumScannedRows)
            .ToListAsync(cancellationToken);
        foreach (var column in uniqueColumns)
        {
            var filter = new Dictionary<string, object?> { [column.Name] = values[column.Name] };
            if (rows.Any(row => row.Id != ignoredRowId && RowMatches(row, filter)))
            {
                throw new ConflictException($"Column '{column.Name}' must be unique: a row with this value already exists.");
            }
        }
    }

    // ---- functions ------------------------------------------------------------------------------

    public async Task<object?> CallFunctionAsync(
        string functionCode,
        IReadOnlyDictionary<string, object?> arguments,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var function = await LoadPublishedAsync(CustomKind.Function, functionCode, cancellationToken);
        return CustomValidation.RunFunction(CustomJson.Read<CustomFunctionBody>(function.PublishedJson!), arguments, now);
    }
}
