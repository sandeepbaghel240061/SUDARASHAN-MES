using System.Globalization;
using MES.Shared.Paging;
using MES.Shared.Security;

namespace MES.Application.Spreadsheets.Definitions;

/// <summary>Shared behaviour of the master data lists: permissions, section name and paging through a list service.</summary>
public abstract class MasterDataImportDefinition : IExcelImportDefinition
{
    public abstract string Key { get; }
    public abstract string Title { get; }
    public virtual string Section => "Master data";
    public virtual string ImportPermission => Permissions.MasterData.Import;
    public virtual string ExportPermission => Permissions.MasterData.Read;
    public abstract IReadOnlyList<SpreadsheetColumn> Columns { get; }

    public abstract Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken);

    public virtual Task PrepareAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>The first column is the code for every master data list.</summary>
    public virtual string? KeyOf(ImportRowValues row)
    {
        return row.RequiredCode(Columns[0].Header);
    }

    /// <summary>One example row. Columns named in <see cref="SampleOverridesAsync"/> get real values instead.</summary>
    public virtual async Task<IReadOnlyList<IReadOnlyList<string>>> BuildSampleRowsAsync(CancellationToken cancellationToken)
    {
        var overrides = await SampleOverridesAsync(cancellationToken);
        IReadOnlyList<string> exampleRow = Columns
            .Select(column => overrides.TryGetValue(column.Header, out var overrideValue) ? overrideValue : column.Example ?? "")
            .ToList();
        return [exampleRow];
    }

    /// <summary>Values for columns that point at other records, so the sample imports without changes.</summary>
    protected virtual Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
    }

    public abstract Task<bool> ExistsAsync(string key, CancellationToken cancellationToken);

    public abstract Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken);

    /// <summary>Reads every page of a list service (500 records at a time).</summary>
    protected static async Task<IReadOnlyList<TItem>> ReadAllPagesAsync<TItem>(
        string? search,
        bool includeInactive,
        Func<PageRequest, Task<PagedResult<TItem>>> readPage)
    {
        var allItems = new List<TItem>();
        var pageNumber = 1;
        while (true)
        {
            var pageResult = await readPage(
                new PageRequest(pageNumber, PageRequest.MaxPageSize, search, includeInactive));
            allItems.AddRange(pageResult.Items);
            if (allItems.Count >= pageResult.TotalCount || pageResult.Items.Count == 0)
            {
                return allItems;
            }
            pageNumber++;
        }
    }

    /// <summary>The preferred code when it exists, otherwise any existing code (empty when there is none).</summary>
    protected static string ExistingCodeOrFirst(IEnumerable<string> existingCodes, string preferredCode)
    {
        var codes = existingCodes.ToList();
        return codes.Contains(preferredCode, StringComparer.OrdinalIgnoreCase) ? preferredCode : codes.FirstOrDefault() ?? "";
    }

    protected static string YesNo(bool value)
    {
        return value ? "Yes" : "No";
    }

    protected static string Number(decimal value)
    {
        return value.ToString("0.##########", CultureInfo.InvariantCulture);
    }

    protected static string Whole(int? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture) ?? "";
    }

    protected static string Date(DateOnly? value)
    {
        return value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
    }

    protected static string[] Row(params string?[] cells)
    {
        return cells.Select(cell => cell ?? "").ToArray();
    }
}
