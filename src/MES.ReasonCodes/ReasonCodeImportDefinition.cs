using MES.Application.Spreadsheets;
using MES.Domain.Common;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;
using MES.Shared.Paging;
using MES.Shared.Security;

namespace MES.ReasonCodes;

/// <summary>
/// Excel import and export of the shared reason catalog. Quality rules and translations are not part of the sheet:
/// an update leaves them as they are.
/// </summary>
internal sealed class ReasonCodeImportDefinition(IReasonCodeCatalogService catalogService) : IExcelImportDefinition
{
    private Dictionary<string, ReasonCodeDto> _reasonCodesByCode = new(StringComparer.OrdinalIgnoreCase);

    public string Key => "reason-codes";
    public string Title => "Reason codes";
    public string Section => "Reason codes";
    public string ImportPermission => Permissions.ReasonCodes.Manage;
    public string ExportPermission => Permissions.ReasonCodes.Read;

    public IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Reason code, upper case.", true, "SMP-CRACK"),
        new("Name", "Name shown in pickers.", true, "Cracked part"),
        new("Description", "Free text.", false, "Crack found after machining"),
        new("Category", "One of: " + string.Join(", ", Enum.GetNames<ReasonCategory>()) + ".", true, "Scrap"),
        new("Parent code", "Code of an existing reason code to group this one under.", false, "SCR"),
        new("Contexts", "Where it is offered, separated by commas. Any of: " + string.Join(", ", Enum.GetNames<ReasonContext>()) + ".", true, "ScrapReport"),
        new("Severity", "One of: " + string.Join(", ", Enum.GetNames<DefectSeverity>()) + ".", false, "Major"),
        new("Requires comment", "Yes or No.", false, "No"),
    ];

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var reasonCodes = await ReadAllAsync(includeInactive, cancellationToken);
        return reasonCodes
            .Where(reasonCode => string.IsNullOrWhiteSpace(search)
                || reasonCode.Code.Contains(search, StringComparison.OrdinalIgnoreCase)
                || reasonCode.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(reasonCode => (IReadOnlyList<string>)new[]
            {
                reasonCode.Code,
                reasonCode.Name,
                reasonCode.Description ?? "",
                reasonCode.Category.ToString(),
                reasonCode.ParentCode ?? "",
                string.Join(", ", reasonCode.Contexts),
                reasonCode.Severity.ToString(),
                reasonCode.RequiresComment ? "Yes" : "No",
            })
            .ToList();
    }

    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        var reasonCodes = await ReadAllAsync(true, cancellationToken);
        _reasonCodesByCode = reasonCodes.ToDictionary(reasonCode => reasonCode.Code, StringComparer.OrdinalIgnoreCase);
    }

    public Task<IReadOnlyList<IReadOnlyList<string>>> BuildSampleRowsAsync(CancellationToken cancellationToken)
    {
        // No parent in the sample, so it imports as it is.
        IReadOnlyList<string> sampleRow = Columns.Select(column => column.Header == "Parent code" ? "" : column.Example ?? "").ToList();
        return Task.FromResult<IReadOnlyList<IReadOnlyList<string>>>([sampleRow]);
    }

    public string? KeyOf(ImportRowValues row)
    {
        return row.RequiredCode("Code");
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return Task.FromResult(_reasonCodesByCode.ContainsKey(key));
    }

    public async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var code = row.RequiredCode("Code");
        var name = row.RequiredText("Name");
        var description = row.OptionalText("Description");
        var category = row.RequiredEnum<ReasonCategory>("Category");
        var severity = row.OptionalEnum<DefectSeverity>("Severity") ?? DefectSeverity.Major;
        var requiresComment = row.OptionalBoolean("Requires comment");
        var contexts = ReadContexts(row.RequiredText("Contexts"));
        Guid? parentId = null;
        if (row.OptionalCode("Parent code") is { } parentCode)
        {
            parentId = _reasonCodesByCode.TryGetValue(parentCode, out var parent)
                ? parent.Id
                : throw new DomainException($"Unknown parent reason code '{parentCode}'.");
        }

        if (recordExists)
        {
            var existing = _reasonCodesByCode[code];
            await catalogService.UpdateAsync(
                existing.Id,
                new UpdateReasonCodeRequest(
                    name,
                    description,
                    category,
                    parentId,
                    contexts,
                    severity,
                    requiresComment,
                    existing.QualityAction,
                    existing.QualityDefectCodeId,
                    existing.QualityMinimumQuantity,
                    existing.Version),
                cancellationToken);
            return;
        }
        var created = await catalogService.CreateAsync(
            new CreateReasonCodeRequest(code, name, description, category, parentId, contexts, severity, requiresComment),
            cancellationToken);
        // A code added earlier in the same sheet can be the parent of a later row.
        _reasonCodesByCode[created.Code] = created;
    }

    private static List<ReasonContext> ReadContexts(string contextsText)
    {
        var contexts = new List<ReasonContext>();
        foreach (var contextName in contextsText.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse<ReasonContext>(contextName.Replace(" ", ""), true, out var context) || !Enum.IsDefined(context))
            {
                throw new DomainException(
                    $"Context '{contextName}' is not valid. Use any of: {string.Join(", ", Enum.GetNames<ReasonContext>())}.");
            }
            if (!contexts.Contains(context))
            {
                contexts.Add(context);
            }
        }
        return contexts;
    }

    private async Task<IReadOnlyList<ReasonCodeDto>> ReadAllAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var allReasonCodes = new List<ReasonCodeDto>();
        var pageNumber = 1;
        while (true)
        {
            var page = await catalogService.ListAsync(
                new PageRequest(pageNumber, PageRequest.MaxPageSize, null, includeInactive),
                new ReasonCodeFilter(null, null, !includeInactive, null),
                cancellationToken);
            allReasonCodes.AddRange(page.Items);
            if (allReasonCodes.Count >= page.TotalCount || page.Items.Count == 0)
            {
                return allReasonCodes;
            }
            pageNumber++;
        }
    }
}
