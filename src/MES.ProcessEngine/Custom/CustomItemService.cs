using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ProcessEngine.Custom;

public interface ICustomItemService
{
    Task<IReadOnlyList<CustomItemSummaryDto>> ListAsync(CustomKind? kind, CancellationToken cancellationToken = default);
    Task<CustomItemDto> GetAsync(CustomKind kind, string code, CancellationToken cancellationToken = default);
    /// <summary>Creates the item, or changes its draft when it exists.</summary>
    Task<CustomItemDto> SaveAsync(CustomKind kind, string code, SaveCustomItemRequest request, CancellationToken cancellationToken = default);
    Task<CustomItemDto> PublishAsync(CustomKind kind, string code, CancellationToken cancellationToken = default);
    Task<CustomItemDto> DiscardDraftAsync(CustomKind kind, string code, CancellationToken cancellationToken = default);
    Task<CustomItemDto> SetActiveAsync(CustomKind kind, string code, bool isActive, CancellationToken cancellationToken = default);
    /// <summary>Deletes an item that was never published.</summary>
    Task DeleteAsync(CustomKind kind, string code, CancellationToken cancellationToken = default);

    /// <summary>The published, active operations: what the designer offers for the step "custom operation".</summary>
    Task<IReadOnlyList<CustomOperationInfoDto>> OperationsAsync(CancellationToken cancellationToken = default);

    Task<TestFunctionResultDto> TestFunctionAsync(TestFunctionRequest request, CancellationToken cancellationToken = default);

    Task<CustomRowPageDto> RowsAsync(string tableCode, IReadOnlyDictionary<string, string?> filter, int skip, int take, CancellationToken cancellationToken = default);
    Task<CustomRowDto> AddRowAsync(string tableCode, CustomRowValuesRequest request, CancellationToken cancellationToken = default);
    Task<CustomRowDto> UpdateRowAsync(string tableCode, Guid rowId, CustomRowValuesRequest request, CancellationToken cancellationToken = default);
    Task DeleteRowAsync(string tableCode, Guid rowId, CancellationToken cancellationToken = default);
    /// <summary>Moves rows older than the given days to the historical database (ODS) and removes them from the live one.</summary>
    Task<ArchiveRowsResultDto> ArchiveRowsAsync(string tableCode, ArchiveRowsRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ArchivedRowDto>> ArchivedRowsAsync(string tableCode, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>The published, active forms (custom.submit): what the portal offers to operators.</summary>
    Task<IReadOnlyList<CustomFormInfoDto>> FormsAsync(CancellationToken cancellationToken = default);

    Task<CustomFormInfoDto> FormAsync(string formCode, CancellationToken cancellationToken = default);

    Task<SubmitFormResultDto> SubmitFormAsync(string formCode, SubmitFormRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Custom tables, functions, operations and forms made by developers in the Process Builder. Drafts are edited by
/// people with custom.design; a second person with custom.publish publishes them; only published definitions run.
/// Rows of custom tables belong to the live database (PDS) and can be archived to the historical one (ODS).
/// </summary>
internal sealed class CustomItemService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    CustomRuntime runtime,
    ICustomDataArchive dataArchive,
    IProcessExecutionService processExecution,
    IReasonCodeRecorder reasonCodeRecorder) : ICustomItemService
{
    private const int MaximumPageSize = 500;
    private const int MaximumArchiveBatch = 1000;

    // ---- definitions ----------------------------------------------------------------------------

    public async Task<IReadOnlyList<CustomItemSummaryDto>> ListAsync(CustomKind? kind, CancellationToken cancellationToken = default)
    {
        await DemandReadAsync(cancellationToken);
        var query = dbContext.CustomDefinitions.AsNoTracking().AsQueryable();
        if (kind is { } wantedKind)
        {
            query = query.Where(definition => definition.Kind == wantedKind);
        }
        var definitions = await query
            .OrderBy(definition => definition.Kind)
            .ThenBy(definition => definition.Code)
            .Take(1000)
            .ToListAsync(cancellationToken);
        return definitions.Select(ToSummary).ToList();
    }

    public async Task<CustomItemDto> GetAsync(CustomKind kind, string code, CancellationToken cancellationToken = default)
    {
        await DemandReadAsync(cancellationToken);
        return ToDto(await LoadAsync(kind, code, tracking: false, cancellationToken));
    }

    public async Task<CustomItemDto> SaveAsync(CustomKind kind, string code, SaveCustomItemRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        var normalizedBody = CustomValidation.Normalize(kind, request.BodyJson);
        var normalizedCode = Guard.Code(code, "Code");
        var definition = await dbContext.CustomDefinitions
            .FirstOrDefaultAsync(candidate => candidate.Kind == kind && candidate.Code == normalizedCode, cancellationToken);
        if (definition is null)
        {
            definition = new CustomDefinition(kind, normalizedCode, request.Name, request.Description, normalizedBody, guard.ActorName);
            dbContext.CustomDefinitions.Add(definition);
            audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), definition.Id.ToString(), $"Custom {kind} {normalizedCode} created");
        }
        else
        {
            definition.ChangeDraft(request.Name, request.Description, normalizedBody, guard.ActorName);
            audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), definition.Id.ToString(), $"Custom {kind} {normalizedCode}: draft {definition.DraftRevision} saved");
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<CustomItemDto> PublishAsync(CustomKind kind, string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Publish, cancellationToken);
        var definition = await LoadAsync(kind, code, tracking: true, cancellationToken);
        await CheckBeforePublishingAsync(definition, cancellationToken);
        definition.Publish(guard.ActorName, clock.UtcNow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(CustomDefinition),
            definition.Id.ToString(),
            $"Custom {kind} {definition.Code}: revision {definition.PublishedRevision} published");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<CustomItemDto> DiscardDraftAsync(CustomKind kind, string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        var definition = await LoadAsync(kind, code, tracking: true, cancellationToken);
        definition.DiscardDraft(guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), definition.Id.ToString(), $"Custom {kind} {definition.Code}: draft discarded");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<CustomItemDto> SetActiveAsync(CustomKind kind, string code, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Publish, cancellationToken);
        var definition = await LoadAsync(kind, code, tracking: true, cancellationToken);
        definition.SetActive(isActive);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(CustomDefinition),
            definition.Id.ToString(),
            $"Custom {kind} {definition.Code} switched {(isActive ? "on" : "off")}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task DeleteAsync(CustomKind kind, string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        var definition = await LoadAsync(kind, code, tracking: true, cancellationToken);
        if (definition.PublishedJson is not null)
        {
            throw new ConflictException($"Custom {kind} {definition.Code} was published; switch it off instead of deleting it.");
        }
        dbContext.CustomDefinitions.Remove(definition);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), definition.Id.ToString(), $"Custom {kind} {definition.Code} deleted");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CustomOperationInfoDto>> OperationsAsync(CancellationToken cancellationToken = default)
    {
        await DemandReadAsync(cancellationToken);
        var operations = await dbContext.CustomDefinitions.AsNoTracking()
            .Where(definition => definition.Kind == CustomKind.Operation && definition.IsActive && definition.PublishedJson != null)
            .OrderBy(definition => definition.Code)
            .ToListAsync(cancellationToken);
        return operations
            .Select(operation =>
            {
                var body = CustomJson.Read<CustomOperationBody>(operation.PublishedJson!);
                return new CustomOperationInfoDto(operation.Code, operation.Name, operation.Description, body.Category, body.Settings, body.Outcomes);
            })
            .ToList();
    }

    public async Task<TestFunctionResultDto> TestFunctionAsync(TestFunctionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        try
        {
            var body = CustomJson.Read<CustomFunctionBody>(request.BodyJson);
            CustomValidation.ValidateFunction(body);
            var arguments = (request.Arguments ?? []).ToDictionary(pair => pair.Key, pair => (object?)pair.Value, StringComparer.OrdinalIgnoreCase);
            var result = CustomValidation.RunFunction(body, arguments, clock.UtcNow);
            return new TestFunctionResultDto(true, ExpressionValues.AsText(result), null, CustomValidation.CheckExamples(body, clock.UtcNow));
        }
        catch (DomainException exception)
        {
            return new TestFunctionResultDto(false, null, exception.Message, []);
        }
    }

    // ---- checks before publishing ---------------------------------------------------------------

    private async Task CheckBeforePublishingAsync(CustomDefinition definition, CancellationToken cancellationToken)
    {
        // The stored draft was checked when it was saved; check it again in case the rules became stricter.
        CustomValidation.Normalize(definition.Kind, definition.DraftJson);
        switch (definition.Kind)
        {
            case CustomKind.Table:
                await CheckTableAsync(definition, cancellationToken);
                break;
            case CustomKind.Function:
                var failures = CustomValidation.CheckExamples(CustomJson.Read<CustomFunctionBody>(definition.DraftJson), clock.UtcNow);
                if (failures.Count > 0)
                {
                    throw new DomainException("The function cannot be published: " + string.Join(" ", failures.Take(3)));
                }
                break;
            case CustomKind.Operation:
                await CheckOperationReferencesAsync(CustomJson.Read<CustomOperationBody>(definition.DraftJson), cancellationToken);
                break;
            case CustomKind.Form:
                await CheckFormReferencesAsync(CustomJson.Read<CustomFormBody>(definition.DraftJson), cancellationToken);
                break;
            case CustomKind.Project:
                var projectProblems = await Projects.ProjectChecks.FindProblemsAsync(
                    dbContext,
                    CustomJson.Read<Projects.CustomProjectBody>(definition.DraftJson),
                    cancellationToken);
                if (projectProblems.Count > 0)
                {
                    throw new DomainException("The project cannot be published: " + string.Join(" ", projectProblems.Take(5)));
                }
                break;
        }
    }

    private async Task CheckTableAsync(CustomDefinition definition, CancellationToken cancellationToken)
    {
        if (definition.PublishedJson is null)
        {
            return;
        }
        var hasRows = await dbContext.CustomTableRows.AnyAsync(row => row.CustomTableId == definition.Id, cancellationToken);
        if (hasRows)
        {
            CustomValidation.CheckTableChangeKeepsRows(
                CustomJson.Read<CustomTableBody>(definition.PublishedJson),
                CustomJson.Read<CustomTableBody>(definition.DraftJson));
        }
    }

    private async Task<CustomTableBody> PublishedTableBodyAsync(string? tableCode, string where, CancellationToken cancellationToken)
    {
        var table = await dbContext.CustomDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.Kind == CustomKind.Table && candidate.Code == (tableCode ?? string.Empty).ToUpper(),
                cancellationToken);
        if (table?.PublishedJson is null)
        {
            throw new DomainException($"{where}: table '{tableCode}' does not exist or is not published.");
        }
        return CustomJson.Read<CustomTableBody>(table.PublishedJson);
    }

    private async Task CheckOperationReferencesAsync(CustomOperationBody body, CancellationToken cancellationToken)
    {
        var actionNumber = 0;
        foreach (var action in body.Actions)
        {
            actionNumber++;
            var label = $"Action {actionNumber}";
            if (action.Type is CustomActionType.TableInsert or CustomActionType.TableUpdate or CustomActionType.TableFind)
            {
                var table = await PublishedTableBodyAsync(action.Target, label, cancellationToken);
                var columnNames = new List<string>();
                if (action.Type != CustomActionType.TableFind)
                {
                    columnNames.AddRange(CustomValidation.ParseAssignments(action.Assignments, label).Select(assignment => assignment.Name));
                }
                else
                {
                    columnNames.AddRange(CustomValidation.ParseAssignments(action.Assignments, label).Select(assignment => assignment.Value));
                }
                columnNames.AddRange(CustomValidation.ParseAssignments(action.Where, label).Select(assignment => assignment.Name));
                foreach (var columnName in columnNames)
                {
                    if (!table.Columns.Any(column => string.Equals(column.Name, columnName, StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new DomainException($"{label}: table {action.Target} has no column '{columnName}'.");
                    }
                }
            }
            else if (action.Type == CustomActionType.CallFunction)
            {
                var function = await dbContext.CustomDefinitions.AsNoTracking()
                    .FirstOrDefaultAsync(
                        candidate => candidate.Kind == CustomKind.Function && candidate.Code == (action.Target ?? string.Empty).ToUpper(),
                        cancellationToken);
                if (function?.PublishedJson is null)
                {
                    throw new DomainException($"{label}: function '{action.Target}' does not exist or is not published.");
                }
                var parameters = CustomJson.Read<CustomFunctionBody>(function.PublishedJson).Parameters;
                foreach (var (parameterName, _) in CustomValidation.ParseAssignments(action.Assignments, label))
                {
                    if (!parameters.Any(parameter => string.Equals(parameter.Name, parameterName, StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new DomainException($"{label}: function {action.Target} has no parameter '{parameterName}'.");
                    }
                }
            }
        }
    }

    private async Task CheckFormReferencesAsync(CustomFormBody body, CancellationToken cancellationToken)
    {
        if (body.SubmitKind == CustomFormSubmitKind.Table)
        {
            var table = await PublishedTableBodyAsync(body.SubmitTarget, "The form", cancellationToken);
            foreach (var field in body.Fields.Where(field => !field.Kind.Equals("Component", StringComparison.OrdinalIgnoreCase)))
            {
                if (!table.Columns.Any(column => string.Equals(column.Name, field.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new DomainException($"Field '{field.Name}' has no column of that name in table {body.SubmitTarget}.");
                }
            }
        }
        else if (body.SubmitKind == CustomFormSubmitKind.Process)
        {
            var processCode = Guard.Code(body.SubmitTarget, "Submit target");
            if (!await dbContext.ProcessDefinitions.AsNoTracking().AnyAsync(definition => definition.Code == processCode, cancellationToken))
            {
                throw new DomainException($"The form starts process {processCode}, which does not exist.");
            }
        }
    }

    // ---- rows -----------------------------------------------------------------------------------

    public async Task<CustomRowPageDto> RowsAsync(
        string tableCode,
        IReadOnlyDictionary<string, string?> filter,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Data, cancellationToken);
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, tableCode, cancellationToken);
        var body = runtime.TableBody(table);
        var typedFilter = TypedFilter(body, filter);
        var rows = await runtime.FindRowsAsync(table, typedFilter, cancellationToken);
        var page = rows
            .OrderByDescending(row => row.CreatedAtUtc)
            .Skip(Math.Max(0, skip))
            .Take(Math.Clamp(take, 1, MaximumPageSize))
            .Select(ToRowDto)
            .ToList();
        return new CustomRowPageDto(page, rows.Count, typedFilter.Count > 0);
    }

    public async Task<CustomRowDto> AddRowAsync(string tableCode, CustomRowValuesRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Data, cancellationToken);
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, tableCode, cancellationToken);
        var row = await runtime.InsertRowAsync(table, ToObjects(request.Values), cancellationToken);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomTableRow), row.Id.ToString(), $"Row added to custom table {table.Code}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToRowDto(row);
    }

    public async Task<CustomRowDto> UpdateRowAsync(string tableCode, Guid rowId, CustomRowValuesRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Data, cancellationToken);
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, tableCode, cancellationToken);
        var row = await LoadRowAsync(table, rowId, cancellationToken);
        await runtime.UpdateRowAsync(table, row, ToObjects(request.Values), cancellationToken);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomTableRow), row.Id.ToString(), $"Row changed in custom table {table.Code}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToRowDto(row);
    }

    public async Task DeleteRowAsync(string tableCode, Guid rowId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Data, cancellationToken);
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, tableCode, cancellationToken);
        var row = await LoadRowAsync(table, rowId, cancellationToken);
        dbContext.CustomTableRows.Remove(row);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomTableRow), row.Id.ToString(), $"Row deleted from custom table {table.Code}");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ArchiveRowsResultDto> ArchiveRowsAsync(string tableCode, ArchiveRowsRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Data, cancellationToken);
        if (request.OlderThanDays < 1)
        {
            throw new DomainException("Give a number of days of at least 1.");
        }
        if (!dataArchive.IsConfigured)
        {
            throw new DomainException("No historical database (ODS) is configured, so rows cannot be archived.");
        }
        var table = await dbContext.CustomDefinitions
            .FirstOrDefaultAsync(candidate => candidate.Kind == CustomKind.Table && candidate.Code == (tableCode ?? string.Empty).ToUpper(), cancellationToken)
            ?? throw new NotFoundException("Custom table", tableCode ?? string.Empty);
        var cutoffUtc = clock.UtcNow.AddDays(-request.OlderThanDays);
        var oldRows = await dbContext.CustomTableRows
            .Where(row => row.CustomTableId == table.Id && row.CreatedAtUtc < cutoffUtc)
            .OrderBy(row => row.CreatedAtUtc)
            .Take(MaximumArchiveBatch)
            .ToListAsync(cancellationToken);
        if (oldRows.Count == 0)
        {
            return new ArchiveRowsResultDto(0);
        }
        await dataArchive.ArchiveRowsAsync(
            oldRows.Select(row => new ArchivedCustomRow(row.Id, table.TenantId, table.Id, table.Code, row.DataJson, row.CreatedAtUtc, row.CreatedBy)).ToList(),
            cancellationToken);
        var archivedIds = oldRows.Select(row => row.Id).ToList();
        await dbContext.CustomTableRows.Where(row => archivedIds.Contains(row.Id)).ExecuteDeleteAsync(cancellationToken);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), table.Id.ToString(), $"Custom table {table.Code}: {oldRows.Count} rows archived to the historical database");
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ArchiveRowsResultDto(oldRows.Count);
    }

    public async Task<IReadOnlyList<ArchivedRowDto>> ArchivedRowsAsync(string tableCode, int skip, int take, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Data, cancellationToken);
        var table = await LoadAsync(CustomKind.Table, tableCode, tracking: false, cancellationToken);
        var rows = await dataArchive.RowsAsync(table.TenantId, table.Code, Math.Max(0, skip), Math.Clamp(take, 1, MaximumPageSize), cancellationToken);
        return rows
            .Select(row => new ArchivedRowDto(row.Id, row.CreatedAtUtc, row.CreatedBy, ProcessVariables.FromJson(row.DataJson)))
            .ToList();
    }

    private async Task<CustomTableRow> LoadRowAsync(CustomDefinition table, Guid rowId, CancellationToken cancellationToken)
    {
        return await dbContext.CustomTableRows.FirstOrDefaultAsync(row => row.Id == rowId && row.CustomTableId == table.Id, cancellationToken)
            ?? throw new NotFoundException("Row", rowId);
    }

    private static Dictionary<string, object?> ToObjects(IReadOnlyDictionary<string, string?> values)
    {
        return values.ToDictionary(pair => pair.Key, pair => (object?)pair.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static Dictionary<string, object?> TypedFilter(CustomTableBody body, IReadOnlyDictionary<string, string?> filter)
    {
        var typedFilter = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (columnName, text) in filter)
        {
            var column = body.Columns.FirstOrDefault(candidate => string.Equals(candidate.Name, columnName, StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException($"The table has no column '{columnName}'.");
            typedFilter[column.Name] = ProcessVariables.Coerce(column.Name, text, column.Type);
        }
        return typedFilter;
    }

    // ---- forms ----------------------------------------------------------------------------------

    public async Task<IReadOnlyList<CustomFormInfoDto>> FormsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Submit, cancellationToken);
        var forms = await dbContext.CustomDefinitions.AsNoTracking()
            .Where(definition => definition.Kind == CustomKind.Form && definition.IsActive && definition.PublishedJson != null)
            .OrderBy(definition => definition.Name)
            .ToListAsync(cancellationToken);
        var infos = new List<CustomFormInfoDto>();
        foreach (var form in forms)
        {
            var body = CustomJson.Read<CustomFormBody>(form.PublishedJson!);
            await FillReasonChoicesAsync(body, cancellationToken);
            infos.Add(new CustomFormInfoDto(form.Code, form.Name, form.Description, body));
        }
        return infos;
    }

    public async Task<CustomFormInfoDto> FormAsync(string formCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Submit, cancellationToken);
        var form = await runtime.LoadPublishedAsync(CustomKind.Form, formCode, cancellationToken);
        var formBody = CustomJson.Read<CustomFormBody>(form.PublishedJson!);
        await FillReasonChoicesAsync(formBody, cancellationToken);
        return new CustomFormInfoDto(form.Code, form.Name, form.Description, formBody);
    }

    public async Task<SubmitFormResultDto> SubmitFormAsync(string formCode, SubmitFormRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Submit, cancellationToken);
        var form = await runtime.LoadPublishedAsync(CustomKind.Form, formCode, cancellationToken);
        var body = CustomJson.Read<CustomFormBody>(form.PublishedJson!);
        var values = ConvertFormValues(body, request.Values);
        await CheckAndRecordReasonCodesAsync(body, values, cancellationToken);
        var successMessage = string.IsNullOrWhiteSpace(body.SuccessMessage) ? "Saved." : body.SuccessMessage!;
        switch (body.SubmitKind)
        {
            case CustomFormSubmitKind.Table:
                var table = await runtime.LoadPublishedAsync(CustomKind.Table, body.SubmitTarget!, cancellationToken);
                var row = await runtime.InsertRowAsync(table, values, cancellationToken);
                audit.Record(AuditAction.BusinessEvent, nameof(CustomTableRow), row.Id.ToString(), $"Form {form.Code} added a row to custom table {table.Code}");
                await dbContext.SaveChangesAsync(cancellationToken);
                return new SubmitFormResultDto(successMessage, row.Id, null);
            case CustomFormSubmitKind.Process:
                var inputs = values
                    .Where(pair => pair.Value is not null)
                    .ToDictionary(pair => pair.Key, pair => ExpressionValues.AsText(pair.Value), StringComparer.OrdinalIgnoreCase);
                var instance = await processExecution.StartAsync(
                    new StartProcessRequest(Guard.Code(body.SubmitTarget, "Submit target"), $"FORM-{form.Code}", null, inputs),
                    cancellationToken);
                return new SubmitFormResultDto(successMessage, null, instance.Number);
            default:
                return new SubmitFormResultDto(successMessage, null, null);
        }
    }

    /// <summary>Gives each ReasonCode field the active codes of its category in the shared catalog (code and name).</summary>
    private async Task FillReasonChoicesAsync(CustomFormBody body, CancellationToken cancellationToken)
    {
        foreach (var field in body.Fields.Where(field => field.Kind.Equals("ReasonCode", StringComparison.OrdinalIgnoreCase)))
        {
            var category = CustomValidation.ReasonCategoryOf(field);
            var codes = await dbContext.ReasonCodes.AsNoTracking()
                .Where(reasonCode => reasonCode.IsActive && reasonCode.Category == category)
                .OrderBy(reasonCode => reasonCode.Code)
                .Take(500)
                .Select(reasonCode => new { reasonCode.Code, reasonCode.Name })
                .ToListAsync(cancellationToken);
            field.Choices = codes.Select(reasonCode => reasonCode.Code).ToList();
            field.Labels = codes.ToDictionary(reasonCode => reasonCode.Code, reasonCode => reasonCode.Name, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// A ReasonCode field must hold an active code of the shared catalog. The use is recorded through the shared
    /// recorder, so it counts in the Pareto across modules and the quality rule of the code (a nonconformance) runs.
    /// </summary>
    private async Task CheckAndRecordReasonCodesAsync(CustomFormBody body, Dictionary<string, object?> values, CancellationToken cancellationToken)
    {
        foreach (var field in body.Fields.Where(field => field.Kind.Equals("ReasonCode", StringComparison.OrdinalIgnoreCase)))
        {
            if (values.GetValueOrDefault(field.Name) is not { } chosen)
            {
                continue;
            }
            var codeText = ExpressionValues.AsText(chosen).Trim().ToUpperInvariant();
            var category = CustomValidation.ReasonCategoryOf(field);
            var reasonCode = await dbContext.ReasonCodes.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Code == codeText && candidate.IsActive && candidate.Category == category, cancellationToken)
                ?? throw new DomainException($"'{codeText}' is not an active {category} code of the reason catalog.");
            values[field.Name] = reasonCode.Code;

            // The codes list where they may be used; pick a quality context the code allows. Without one, only the check is done.
            MES.Domain.ReasonCodes.ReasonContext? context = null;
            if (reasonCode.AppliesTo(MES.Domain.ReasonCodes.ReasonContext.NonconformanceReport))
            {
                context = MES.Domain.ReasonCodes.ReasonContext.NonconformanceReport;
            }
            else if (reasonCode.AppliesTo(MES.Domain.ReasonCodes.ReasonContext.InspectionDecision))
            {
                context = MES.Domain.ReasonCodes.ReasonContext.InspectionDecision;
            }
            if (context is null)
            {
                continue;
            }
            decimal? quantity = null;
            if (values.GetValueOrDefault("quantity") is { } quantityValue
                && decimal.TryParse(ExpressionValues.AsText(quantityValue), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsedQuantity))
            {
                quantity = parsedQuantity;
            }
            var comment = values.GetValueOrDefault("description") is { } descriptionValue ? ExpressionValues.AsText(descriptionValue) : null;
            await reasonCodeRecorder.RecordAsync(
                new ReasonCapture(
                    context.Value,
                    reasonCode.Code,
                    comment,
                    new MES.Domain.ReasonCodes.ReasonEventFacts(comment, quantity, SourceType: "CustomForm")),
                cancellationToken);
        }
    }

    private static Dictionary<string, object?> ConvertFormValues(CustomFormBody body, IReadOnlyDictionary<string, string?> given)
    {
        foreach (var givenName in given.Keys)
        {
            if (!body.Fields.Any(field => string.Equals(field.Name, givenName, StringComparison.OrdinalIgnoreCase)
                && !field.Kind.Equals("Component", StringComparison.OrdinalIgnoreCase)))
            {
                throw new DomainException($"The form has no field '{givenName}'.");
            }
        }
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in body.Fields.Where(field => !field.Kind.Equals("Component", StringComparison.OrdinalIgnoreCase)))
        {
            given.TryGetValue(field.Name, out var text);
            if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(field.DefaultValue))
            {
                text = field.DefaultValue;
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                if (field.IsRequired)
                {
                    throw new DomainException($"'{field.Label ?? field.Name}' is required.");
                }
                values[field.Name] = null;
                continue;
            }
            if (field.Kind.Equals("Choice", StringComparison.OrdinalIgnoreCase) && !field.Choices.Contains(text, StringComparer.OrdinalIgnoreCase))
            {
                throw new DomainException($"'{text}' is not one of the choices of '{field.Label ?? field.Name}'.");
            }
            values[field.Name] = ProcessVariables.Coerce(field.Name, text, CustomValidation.TypeOfField(field));
        }
        return values;
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task DemandReadAsync(CancellationToken cancellationToken)
    {
        if (await guard.HasAsync(Permissions.Process.Read, cancellationToken))
        {
            return;
        }
        await guard.DemandAsync(Permissions.Custom.Read, cancellationToken);
    }

    private async Task<CustomDefinition> LoadAsync(CustomKind kind, string code, bool tracking, CancellationToken cancellationToken)
    {
        var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
        var query = dbContext.CustomDefinitions.AsQueryable();
        if (!tracking)
        {
            query = query.AsNoTracking();
        }
        return await query.FirstOrDefaultAsync(candidate => candidate.Kind == kind && candidate.Code == normalizedCode, cancellationToken)
            ?? throw new NotFoundException($"Custom {kind.ToString().ToLowerInvariant()}", code ?? string.Empty);
    }

    internal static CustomItemSummaryDto ToSummary(CustomDefinition definition)
    {
        return new CustomItemSummaryDto(
            definition.Id,
            definition.Kind,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.Status,
            definition.IsActive,
            definition.DraftRevision,
            definition.PublishedRevision,
            definition.HasUnpublishedChanges,
            definition.LastEditedBy,
            definition.PublishedBy,
            definition.PublishedAtUtc);
    }

    private static CustomItemDto ToDto(CustomDefinition definition)
    {
        return new CustomItemDto(ToSummary(definition), definition.Version, definition.DraftJson, definition.PublishedJson);
    }

    private static CustomRowDto ToRowDto(CustomTableRow row)
    {
        return new CustomRowDto(row.Id, row.Version, row.CreatedAtUtc, row.CreatedBy, ProcessVariables.FromJson(row.DataJson));
    }
}
