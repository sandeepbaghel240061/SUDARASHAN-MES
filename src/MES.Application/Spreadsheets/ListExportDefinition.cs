using System.Collections;
using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using MES.Shared.Paging;

namespace MES.Application.Spreadsheets;

/// <summary>
/// Full Excel export of any list that a service already returns as a page of DTOs. The columns are the simple
/// properties of the DTO (text, numbers, dates, yes/no, enums, ids); nested lists and objects are left out. Because
/// the rows come from the module's own list service, its permission check, tenant scoping and filters apply.
/// </summary>
public sealed class ListExportDefinition<TItem> : IExcelImportDefinition
{
    private static readonly PropertyInfo[] ExportedProperties = typeof(TItem)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.CanRead && property.GetIndexParameters().Length == 0 && IsExportable(property.PropertyType))
        .Where(property => property.Name != "Version")
        .ToArray();

    private readonly Func<PageRequest, CancellationToken, Task<PagedResult<TItem>>> _readPage;

    public ListExportDefinition(
        string key,
        string title,
        string section,
        string exportPermission,
        Func<PageRequest, CancellationToken, Task<PagedResult<TItem>>> readPage)
    {
        Key = key;
        Title = title;
        Section = section;
        ExportPermission = exportPermission;
        _readPage = readPage;
        Columns = ExportedProperties
            .Select(property => new SpreadsheetColumn(Humanize(property.Name), "Exported value (read only)."))
            .ToList();
    }

    public string Key { get; }
    public string Title { get; }
    public string Section { get; }
    public string ExportPermission { get; }
    public string ImportPermission => ExportPermission;
    public IReadOnlyList<SpreadsheetColumn> Columns { get; }
    public bool SupportsImport => false;

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var exportedRows = new List<IReadOnlyList<string>>();
        var pageNumber = 1;
        while (true)
        {
            var page = await _readPage(
                new PageRequest(pageNumber, PageRequest.MaxPageSize, search, includeInactive),
                cancellationToken);
            foreach (var item in page.Items)
            {
                exportedRows.Add(ExportedProperties.Select(property => FormatValue(property.GetValue(item))).ToList());
            }
            if (exportedRows.Count >= page.TotalCount || page.Items.Count == 0)
            {
                return exportedRows;
            }
            pageNumber++;
        }
    }

    public Task PrepareAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public string? KeyOf(ImportRowValues row) => throw new NotSupportedException();

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
        => throw new NotSupportedException();

    private static bool IsExportable(Type propertyType)
    {
        var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(Guid)
            || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly)
            || type == typeof(TimeOnly) || type == typeof(TimeSpan))
        {
            return true;
        }
        // A short list of simple values (for example the contexts of a reason code) becomes one comma-separated cell.
        if (type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type) && type.IsGenericType)
        {
            var elementType = type.GetGenericArguments()[0];
            return elementType.IsEnum || elementType == typeof(string) || elementType == typeof(Guid);
        }
        return false;
    }

    private static string FormatValue(object? value)
    {
        return value switch
        {
            null => "",
            string text => text,
            bool flag => flag ? "Yes" : "No",
            DateTimeOffset moment => moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            DateTime moment => moment.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            IEnumerable items => string.Join(", ", items.Cast<object?>().Select(FormatValue)),
            _ => value.ToString() ?? "",
        };
    }

    private static string Humanize(string propertyName)
    {
        var spaced = System.Text.RegularExpressions.Regex.Replace(propertyName, "(?<=[a-z0-9])(?=[A-Z])", " ");
        return spaced.Length == 0 ? spaced : char.ToUpperInvariant(spaced[0]) + spaced[1..].ToLowerInvariant();
    }
}

public static class ExcelListExportRegistration
{
    /// <summary>
    /// Adds the full Excel export of a list to the import/export centre and the page buttons. Called from a
    /// module's own dependency injection class, next to the registration of the list service.
    /// </summary>
    public static IServiceCollection AddExcelListExport<TItem>(
        this IServiceCollection services,
        string key,
        string title,
        string section,
        string exportPermission,
        Func<IServiceProvider, PageRequest, CancellationToken, Task<PagedResult<TItem>>> readPage)
    {
        services.AddScoped<IExcelImportDefinition>(serviceProvider => new ListExportDefinition<TItem>(
            key,
            title,
            section,
            exportPermission,
            (pageRequest, cancellationToken) => readPage(serviceProvider, pageRequest, cancellationToken)));
        return services;
    }
}
