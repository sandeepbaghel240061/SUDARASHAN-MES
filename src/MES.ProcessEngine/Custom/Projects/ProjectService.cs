using System.Security.Cryptography;
using System.Text;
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

namespace MES.ProcessEngine.Custom.Projects;

/// <summary>
/// Projects (solutions) built in the Process Builder: a project groups processes, rules, custom tables, functions,
/// operations and forms with a portal menu, dashboards and settings. The project definition itself is a custom item
/// of the kind Project, so it has a draft, a published copy and four-eyes publishing like every other custom item
/// (use <see cref="ICustomItemService"/> to save, publish or discard it). This service adds templates, the
/// explorer view, switching a project on for a plant or the whole tenant, the portal menu and screens, and packages.
/// </summary>
public interface IProjectService
{
    IReadOnlyList<ProjectTemplateDto> Templates();
    Task<CustomItemDto> CreateFromTemplateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);
    /// <summary>Makes your own project from an existing one (for example the sample): every item and process is copied as a draft under the new code.</summary>
    Task<CustomItemDto> CopyAsync(string sourceProjectCode, CopyProjectRequest request, CancellationToken cancellationToken = default);
    Task<ProjectExplorerDto> ExplorerAsync(string projectCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectEnablementDto>> SetEnabledAsync(string projectCode, SetProjectEnabledRequest request, CancellationToken cancellationToken = default);

    Task<ProjectPackageDto> ExportAsync(string projectCode, CancellationToken cancellationToken = default);
    Task<ImportProjectResultDto> ImportAsync(ImportProjectRequest request, CancellationToken cancellationToken = default);

    /// <summary>The menus of the projects that are published, switched on and open to the signed-in person.</summary>
    Task<IReadOnlyList<ProjectMenuDto>> MenuAsync(CancellationToken cancellationToken = default);
    Task<ProjectScreenDto> ScreenAsync(string projectCode, string entryKey, CancellationToken cancellationToken = default);
    Task<StartProjectProcessResultDto> StartProcessAsync(string projectCode, string entryKey, CancellationToken cancellationToken = default);
}

internal sealed class ProjectService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ICustomItemService customItems,
    IProcessLibraryService library,
    IProcessDesignService processDesign,
    IProcessExecutionService processExecution) : IProjectService
{
    private const int MaximumProjectCodeLength = 20;
    private const int MaximumScreenRows = 200;
    private const int PackageFormatVersion = 1;

    public IReadOnlyList<ProjectTemplateDto> Templates()
    {
        return ProjectTemplates.All
            .Select(template =>
            {
                var content = template.Build("X");
                var contents = new List<string>();
                contents.AddRange(content.Tables.Select(table => "Table: " + table.Name));
                contents.AddRange(content.Functions.Select(function => "Function: " + function.Name));
                contents.AddRange(content.Operations.Select(operation => "Operation: " + operation.Name));
                contents.AddRange(content.Forms.Select(form => "Form: " + form.Name));
                contents.AddRange(content.Processes.Select(process => "Process: " + process.Name));
                contents.AddRange(content.Dashboards.Select(dashboard => "Dashboard: " + dashboard.Title));
                return new ProjectTemplateDto(template.Code, template.Name, template.Description, contents);
            })
            .ToList();
    }

    public async Task<CustomItemDto> CreateFromTemplateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        var template = ProjectTemplates.Find(request.TemplateCode)
            ?? throw new DomainException($"Template '{request.TemplateCode}' does not exist.");
        var projectCode = Guard.Code(request.ProjectCode, "Project code");
        if (projectCode.Length > MaximumProjectCodeLength)
        {
            throw new DomainException($"The project code can have at most {MaximumProjectCodeLength} characters (it starts the code of every item).");
        }
        var alreadyExists = await dbContext.CustomDefinitions.AsNoTracking()
            .AnyAsync(definition => definition.Kind == CustomKind.Project && definition.Code == projectCode, cancellationToken);
        if (alreadyExists)
        {
            throw new ConflictException($"Project {projectCode} already exists.");
        }

        var content = template.Build(projectCode);
        var body = new CustomProjectBody { Template = template.Code };
        foreach (var table in content.Tables)
        {
            await SaveItemAsync(CustomKind.Table, projectCode, table.Suffix, table.Name, table.Description, CustomJson.Write(table.Body), body, cancellationToken);
        }
        foreach (var function in content.Functions)
        {
            await SaveItemAsync(CustomKind.Function, projectCode, function.Suffix, function.Name, function.Description, CustomJson.Write(function.Body), body, cancellationToken);
        }
        foreach (var operation in content.Operations)
        {
            await SaveItemAsync(CustomKind.Operation, projectCode, operation.Suffix, operation.Name, operation.Description, CustomJson.Write(operation.Body), body, cancellationToken);
        }
        foreach (var form in content.Forms)
        {
            await SaveItemAsync(CustomKind.Form, projectCode, form.Suffix, form.Name, form.Description, CustomJson.Write(form.Body), body, cancellationToken);
        }
        foreach (var process in content.Processes)
        {
            var processCode = $"{projectCode}-{process.Suffix}";
            await processDesign.CreateAsync(
                new CreateProcessRequest(processCode, process.Name, process.Description, template.Name, false, null, null, process.GraphJson),
                cancellationToken);
            body.Processes.Add(processCode);
        }
        body.Dashboards.AddRange(content.Dashboards);
        body.Menu.AddRange(content.Menu);

        var saved = await customItems.SaveAsync(
            CustomKind.Project,
            projectCode,
            new SaveCustomItemRequest(request.Name, request.Description ?? template.Description, CustomJson.Write(body)),
            cancellationToken);
        return saved;
    }

    public async Task<CustomItemDto> CopyAsync(string sourceProjectCode, CopyProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        var source = await LoadProjectAsync(sourceProjectCode, cancellationToken);
        var newCode = Guard.Code(request.NewCode, "New project code");
        if (newCode.Length > MaximumProjectCodeLength)
        {
            throw new DomainException($"The project code can have at most {MaximumProjectCodeLength} characters.");
        }
        if (await dbContext.CustomDefinitions.AsNoTracking().AnyAsync(definition => definition.Kind == CustomKind.Project && definition.Code == newCode, cancellationToken))
        {
            throw new ConflictException($"Project {newCode} already exists.");
        }
        var oldPrefix = source.Code + "-";
        var newPrefix = newCode + "-";
        // Codes that start with the project code are renamed everywhere they appear (references between items, menu, dashboards, process steps).
        string Rename(string text) => text.Replace(oldPrefix, newPrefix, StringComparison.Ordinal);

        var sourceBody = CustomJson.Read<CustomProjectBody>(source.PublishedJson ?? source.DraftJson);
        foreach (var item in sourceBody.Items)
        {
            var definition = await dbContext.CustomDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.Code == item.Code.ToUpper(), cancellationToken)
                ?? throw new DomainException($"{item.Kind} {item.Code} of the project does not exist.");
            var newItemCode = definition.Code.StartsWith(oldPrefix, StringComparison.Ordinal) ? Rename(definition.Code) : definition.Code;
            if (newItemCode == definition.Code)
            {
                // A shared item that does not belong to the project is referenced, not copied.
                continue;
            }
            await customItems.SaveAsync(
                item.Kind,
                newItemCode,
                new SaveCustomItemRequest(definition.Name, definition.Description, Rename(definition.PublishedJson ?? definition.DraftJson)),
                cancellationToken);
        }
        foreach (var processCode in sourceBody.Processes)
        {
            var package = await library.ExportAsync(processCode, null, cancellationToken);
            var newProcessCode = package.Code.StartsWith(oldPrefix, StringComparison.Ordinal) ? Rename(package.Code) : null;
            if (newProcessCode is null)
            {
                continue;
            }
            await processDesign.CreateAsync(
                new CreateProcessRequest(newProcessCode, package.Name, package.Description, package.Category, false, null, null, Rename(package.GraphJson)),
                cancellationToken);
        }
        var newBody = Rename(CustomJson.Write(sourceBody));
        var copiedBody = CustomJson.Read<CustomProjectBody>(newBody);
        copiedBody.Template = sourceBody.Template;
        return await customItems.SaveAsync(
            CustomKind.Project,
            newCode,
            new SaveCustomItemRequest(request.NewName, $"Copy of {source.Code}. {source.Description}".Trim(), CustomJson.Write(copiedBody)),
            cancellationToken);
    }

    private async Task SaveItemAsync(
        CustomKind kind,
        string projectCode,
        string suffix,
        string name,
        string description,
        string bodyJson,
        CustomProjectBody projectBody,
        CancellationToken cancellationToken)
    {
        var itemCode = $"{projectCode}-{suffix}";
        await customItems.SaveAsync(kind, itemCode, new SaveCustomItemRequest(name, description, bodyJson), cancellationToken);
        projectBody.Items.Add(new ProjectItemReference { Kind = kind, Code = itemCode });
    }

    // ---- explorer -------------------------------------------------------------------------------

    public async Task<ProjectExplorerDto> ExplorerAsync(string projectCode, CancellationToken cancellationToken = default)
    {
        await DemandReadAsync(cancellationToken);
        var project = await LoadProjectAsync(projectCode, cancellationToken);
        var body = CustomJson.Read<CustomProjectBody>(project.DraftJson);
        var parts = await DescribePartsAsync(body, cancellationToken);
        var problems = await ProjectChecks.FindProblemsAsync(dbContext, body, cancellationToken);
        var enablements = await EnablementsOfAsync(project.Code, cancellationToken);
        return new ProjectExplorerDto(
            project.Code,
            project.Name,
            project.Description,
            project.Status,
            project.IsActive,
            project.HasUnpublishedChanges,
            project.DraftRevision,
            project.PublishedRevision,
            body.Template,
            parts,
            problems,
            enablements,
            body.Menu.Count,
            body.Dashboards.Count,
            body.Settings.Count);
    }

    private async Task<List<ProjectPartDto>> DescribePartsAsync(CustomProjectBody body, CancellationToken cancellationToken)
    {
        var parts = new List<ProjectPartDto>();
        var itemCodes = body.Items.Select(item => item.Code.ToUpperInvariant()).Distinct().ToList();
        var definitions = await dbContext.CustomDefinitions.AsNoTracking()
            .Where(definition => itemCodes.Contains(definition.Code))
            .ToListAsync(cancellationToken);
        foreach (var item in body.Items)
        {
            var definition = definitions.FirstOrDefault(candidate => candidate.Kind == item.Kind && candidate.Code == item.Code.ToUpperInvariant());
            parts.Add(definition is null
                ? new ProjectPartDto(item.Kind.ToString(), item.Code, item.Code, "Missing")
                : new ProjectPartDto(item.Kind.ToString(), definition.Code, definition.Name, StateOf(definition)));
        }

        var processCodes = body.Processes.Select(code => code.ToUpperInvariant()).ToList();
        var processes = await dbContext.ProcessDefinitions.AsNoTracking()
            .Where(definition => processCodes.Contains(definition.Code))
            .Select(definition => new { definition.Code, definition.Name, definition.ActiveVersionNumber })
            .ToListAsync(cancellationToken);
        foreach (var code in body.Processes)
        {
            var process = processes.FirstOrDefault(candidate => candidate.Code == code.ToUpperInvariant());
            parts.Add(process is null
                ? new ProjectPartDto("Process", code, code, "Missing")
                : new ProjectPartDto("Process", process.Code, process.Name, process.ActiveVersionNumber is null ? "Draft" : "Published"));
        }

        var ruleCodes = body.Rules.Select(code => code.ToUpperInvariant()).ToList();
        var rules = await dbContext.BusinessRules.AsNoTracking()
            .Where(rule => ruleCodes.Contains(rule.Code))
            .Select(rule => new { rule.Code, rule.Name, rule.Status })
            .ToListAsync(cancellationToken);
        foreach (var code in body.Rules)
        {
            var rule = rules.FirstOrDefault(candidate => candidate.Code == code.ToUpperInvariant());
            parts.Add(rule is null
                ? new ProjectPartDto("Rule", code, code, "Missing")
                : new ProjectPartDto("Rule", rule.Code, rule.Name, rule.Status == RuleStatus.Active ? "Published" : "Draft"));
        }
        return parts;
    }

    private static string StateOf(CustomDefinition definition)
    {
        if (definition.PublishedJson is null)
        {
            return "Draft";
        }
        if (!definition.IsActive)
        {
            return "Off";
        }
        return definition.HasUnpublishedChanges ? "Changed" : "Published";
    }

    // ---- enabling -------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ProjectEnablementDto>> SetEnabledAsync(string projectCode, SetProjectEnabledRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Publish, cancellationToken);
        var project = await LoadProjectAsync(projectCode, cancellationToken);
        if (request.Enabled)
        {
            if (project.PublishedJson is null)
            {
                throw new DomainException($"Project {project.Code} has not been published; publish it before switching it on.");
            }
            if (request.PlantId is { } plantId && !await dbContext.Plants.AsNoTracking().AnyAsync(plant => plant.Id == plantId, cancellationToken))
            {
                throw new NotFoundException("Plant", plantId);
            }
            var alreadyOn = await dbContext.CustomProjectEnablements
                .AnyAsync(enablement => enablement.ProjectCode == project.Code && enablement.PlantId == request.PlantId, cancellationToken);
            if (!alreadyOn)
            {
                dbContext.CustomProjectEnablements.Add(new CustomProjectEnablement(project.Code, request.PlantId, guard.ActorName));
                audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), project.Id.ToString(), $"Project {project.Code} switched on ({(request.PlantId is null ? "whole tenant" : "one plant")})");
            }
        }
        else
        {
            var rows = await dbContext.CustomProjectEnablements
                .Where(enablement => enablement.ProjectCode == project.Code && enablement.PlantId == request.PlantId)
                .ToListAsync(cancellationToken);
            dbContext.CustomProjectEnablements.RemoveRange(rows);
            audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), project.Id.ToString(), $"Project {project.Code} switched off ({(request.PlantId is null ? "whole tenant" : "one plant")})");
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return await EnablementsOfAsync(project.Code, cancellationToken);
    }

    private async Task<IReadOnlyList<ProjectEnablementDto>> EnablementsOfAsync(string projectCode, CancellationToken cancellationToken)
    {
        var rows = await dbContext.CustomProjectEnablements.AsNoTracking()
            .Where(enablement => enablement.ProjectCode == projectCode)
            .ToListAsync(cancellationToken);
        var plantIds = rows.Where(row => row.PlantId != null).Select(row => row.PlantId!.Value).ToList();
        var plantNames = await dbContext.Plants.AsNoTracking()
            .Where(plant => plantIds.Contains(plant.Id))
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Name, cancellationToken);
        return rows
            .Select(row => new ProjectEnablementDto(
                row.Id,
                row.PlantId,
                row.PlantId is { } plantId ? plantNames.GetValueOrDefault(plantId) : null,
                row.EnabledBy))
            .ToList();
    }

    // ---- packages -------------------------------------------------------------------------------

    public async Task<ProjectPackageDto> ExportAsync(string projectCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Read, cancellationToken);
        var project = await LoadProjectAsync(projectCode, cancellationToken);
        if (project.PublishedJson is null)
        {
            throw new DomainException($"Project {project.Code} has not been published; only a released project can be exported.");
        }
        var body = CustomJson.Read<CustomProjectBody>(project.PublishedJson);
        var packagedItems = new List<CustomItemPackageDto>();
        foreach (var item in body.Items)
        {
            var definition = await dbContext.CustomDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.Code == item.Code.ToUpper(), cancellationToken);
            if (definition?.PublishedJson is null)
            {
                throw new DomainException($"{item.Kind} {item.Code} of the project has not been published.");
            }
            packagedItems.Add(new CustomItemPackageDto(definition.Kind, definition.Code, definition.Name, definition.Description, definition.PublishedJson));
        }
        var packagedProcesses = new List<ProcessPackageDto>();
        foreach (var processCode in body.Processes)
        {
            packagedProcesses.Add(await library.ExportAsync(processCode, null, cancellationToken));
        }
        var projectItem = new CustomItemPackageDto(CustomKind.Project, project.Code, project.Name, project.Description, project.PublishedJson);
        audit.Record(AuditAction.BusinessEvent, nameof(CustomDefinition), project.Id.ToString(), $"Project {project.Code} exported");
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ProjectPackageDto(
            PackageFormatVersion,
            projectItem,
            packagedItems,
            packagedProcesses,
            body.Rules.Select(code => code.ToUpperInvariant()).ToList(),
            ChecksumOf(projectItem, packagedItems, packagedProcesses),
            guard.ActorName,
            clock.UtcNow);
    }

    public async Task<ImportProjectResultDto> ImportAsync(ImportProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Custom.Design, cancellationToken);
        var package = request.Package ?? throw new DomainException("The package is empty.");
        if (package.FormatVersion != PackageFormatVersion || package.Project.Kind != CustomKind.Project)
        {
            throw new DomainException("This is not a project package this version can read.");
        }
        if (!string.Equals(package.Checksum, ChecksumOf(package.Project, package.Items, package.Processes), StringComparison.Ordinal))
        {
            throw new DomainException("The package was changed after it was exported (checksum does not match); it was not imported.");
        }
        var targetCode = string.IsNullOrWhiteSpace(request.NewCode) ? package.Project.Code : Guard.Code(request.NewCode, "New code");
        if (!string.Equals(targetCode, package.Project.Code, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("A project keeps its code on import (its items are named after it); import it into another system or remove the existing one.");
        }

        var importedItems = new List<string>();
        foreach (var item in package.Items.OrderBy(item => item.Kind switch
        {
            CustomKind.Table => 0,
            CustomKind.Function => 1,
            CustomKind.Operation => 2,
            _ => 3,
        }))
        {
            if (await SaveDraftIfDifferentAsync(item, cancellationToken))
            {
                importedItems.Add($"{item.Kind} {item.Code}");
            }
        }
        var importedProcesses = new List<string>();
        foreach (var process in package.Processes)
        {
            var result = await library.ImportAsync(new ImportPackageRequest(process, null), cancellationToken);
            importedProcesses.Add($"{result.ProcessCode} (version {result.VersionNumber})");
        }
        if (await SaveDraftIfDifferentAsync(package.Project, cancellationToken))
        {
            importedItems.Add($"Project {package.Project.Code}");
        }

        var body = CustomJson.Read<CustomProjectBody>(package.Project.BodyJson);
        var existingRules = await dbContext.BusinessRules.AsNoTracking()
            .Where(rule => body.Rules.Select(code => code.ToUpper()).Contains(rule.Code))
            .Select(rule => rule.Code)
            .ToListAsync(cancellationToken);
        var missingRules = body.Rules.Where(code => !existingRules.Contains(code.ToUpperInvariant())).Select(code => code.ToUpperInvariant()).ToList();
        return new ImportProjectResultDto(package.Project.Code, importedItems, importedProcesses, missingRules);
    }

    private async Task<bool> SaveDraftIfDifferentAsync(CustomItemPackageDto item, CancellationToken cancellationToken)
    {
        var normalizedBody = CustomValidation.Normalize(item.Kind, item.BodyJson);
        var existing = await dbContext.CustomDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.Code == item.Code.ToUpper(), cancellationToken);
        if (existing is not null && existing.DraftJson == normalizedBody)
        {
            return false;
        }
        await customItems.SaveAsync(item.Kind, item.Code, new SaveCustomItemRequest(item.Name, item.Description, normalizedBody), cancellationToken);
        return true;
    }

    private static string ChecksumOf(CustomItemPackageDto project, IReadOnlyList<CustomItemPackageDto> items, IReadOnlyList<ProcessPackageDto> processes)
    {
        var builder = new StringBuilder();
        builder.Append("P|").Append(project.Code).Append('|').Append(project.BodyJson);
        foreach (var item in items.OrderBy(item => item.Kind).ThenBy(item => item.Code, StringComparer.Ordinal))
        {
            builder.Append('\n').Append(item.Kind).Append('|').Append(item.Code).Append('|').Append(item.BodyJson);
        }
        foreach (var process in processes.OrderBy(process => process.Code, StringComparer.Ordinal))
        {
            builder.Append("\nX|").Append(process.Code).Append('|').Append(process.Checksum);
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();
    }

    // ---- portal ---------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ProjectMenuDto>> MenuAsync(CancellationToken cancellationToken = default)
    {
        if (!await guard.HasAsync(Permissions.Custom.Submit, cancellationToken))
        {
            return [];
        }
        var projects = await OpenProjectsAsync(cancellationToken);
        var menus = new List<ProjectMenuDto>();
        foreach (var project in projects)
        {
            var body = CustomJson.Read<CustomProjectBody>(project.PublishedJson!);
            var visibleEntries = new List<ProjectMenuEntryDto>();
            foreach (var entry in body.Menu)
            {
                if (await MayOpenAsync(entry, cancellationToken))
                {
                    visibleEntries.Add(new ProjectMenuEntryDto(entry.Key, entry.Title, entry.Group, entry.Kind, entry.Target));
                }
            }
            if (visibleEntries.Count > 0)
            {
                menus.Add(new ProjectMenuDto(project.Code, project.Name, visibleEntries));
            }
        }
        return menus;
    }

    public async Task<ProjectScreenDto> ScreenAsync(string projectCode, string entryKey, CancellationToken cancellationToken = default)
    {
        var (project, body, entry) = await OpenEntryAsync(projectCode, entryKey, cancellationToken);
        switch (entry.Kind)
        {
            case ProjectMenuKind.Form:
                var form = await customItems.FormAsync(entry.Target, cancellationToken);
                return Screen(project, entry) with { Form = form };
            case ProjectMenuKind.Table:
                var (columns, rows) = await ReadTableAsync(entry.Target, cancellationToken);
                return Screen(project, entry) with { Columns = columns, Rows = rows };
            case ProjectMenuKind.Dashboard:
                var dashboard = body.Dashboards.First(candidate => string.Equals(candidate.Code, entry.Target, StringComparison.OrdinalIgnoreCase));
                var tiles = new List<DashboardTileValueDto>();
                foreach (var tile in dashboard.Tiles)
                {
                    tiles.Add(await ComputeTileAsync(tile, cancellationToken));
                }
                return Screen(project, entry) with { Tiles = tiles };
            case ProjectMenuKind.Process:
                return Screen(project, entry) with { ProcessCode = entry.Target.ToUpperInvariant() };
            default:
                return Screen(project, entry) with { LinkTarget = entry.Target };
        }
    }

    public async Task<StartProjectProcessResultDto> StartProcessAsync(string projectCode, string entryKey, CancellationToken cancellationToken = default)
    {
        var (_, _, entry) = await OpenEntryAsync(projectCode, entryKey, cancellationToken);
        if (entry.Kind != ProjectMenuKind.Process)
        {
            throw new DomainException("This menu entry does not start a process.");
        }
        var instance = await processExecution.StartAsync(new StartProcessRequest(entry.Target, null, null, null), cancellationToken);
        return new StartProjectProcessResultDto(instance.Number, instance.ProcessCode);
    }

    private static ProjectScreenDto Screen(CustomDefinition project, ProjectMenuEntry entry)
    {
        return new ProjectScreenDto(project.Code, project.Name, entry.Key, entry.Title, entry.Kind, null, null, null, null, null, null);
    }

    private async Task<(CustomColumn[] Columns, List<CustomRowDto> Rows)> ReadTableAsync(string tableCode, CancellationToken cancellationToken)
    {
        var table = await dbContext.CustomDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(definition => definition.Kind == CustomKind.Table && definition.Code == tableCode.ToUpper(), cancellationToken);
        if (table?.PublishedJson is null || !table.IsActive)
        {
            throw new DomainException($"Table {tableCode} is not published or is switched off.");
        }
        var body = CustomJson.Read<CustomTableBody>(table.PublishedJson);
        var rows = await dbContext.CustomTableRows.AsNoTracking()
            .Where(row => row.CustomTableId == table.Id)
            .OrderByDescending(row => row.CreatedAtUtc)
            .Take(MaximumScreenRows)
            .ToListAsync(cancellationToken);
        var dtos = rows
            .Select(row => new CustomRowDto(row.Id, row.Version, row.CreatedAtUtc, row.CreatedBy, new Dictionary<string, object?>(ProcessVariables.FromJson(row.DataJson))))
            .ToList();
        return ([.. body.Columns], dtos);
    }

    private async Task<DashboardTileValueDto> ComputeTileAsync(ProjectDashboardTile tile, CancellationToken cancellationToken)
    {
        var table = await dbContext.CustomDefinitions.AsNoTracking()
            .FirstOrDefaultAsync(definition => definition.Kind == CustomKind.Table && definition.Code == tile.Table.ToUpper(), cancellationToken);
        if (table?.PublishedJson is null)
        {
            return new DashboardTileValueDto(tile.Title, "n/a", 0, false);
        }
        var rows = await dbContext.CustomTableRows.AsNoTracking()
            .Where(row => row.CustomTableId == table.Id)
            .OrderBy(row => row.CreatedAtUtc)
            .Take(CustomRuntime.MaximumScannedRows)
            .ToListAsync(cancellationToken);
        var isPartial = rows.Count >= CustomRuntime.MaximumScannedRows;
        var numbers = new List<decimal>();
        var groupTotals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var rowsUsed = 0;
        foreach (var row in rows)
        {
            var values = ProcessVariables.FromJson(row.DataJson);
            if (!string.IsNullOrWhiteSpace(tile.FilterColumn))
            {
                values.TryGetValue(tile.FilterColumn, out var filterValue);
                var rowText = filterValue is null ? string.Empty : ExpressionValues.AsText(filterValue);
                if (!string.Equals(rowText, tile.FilterValue, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }
            rowsUsed++;
            if (!string.IsNullOrWhiteSpace(tile.GroupByColumn))
            {
                values.TryGetValue(tile.GroupByColumn, out var groupValue);
                var groupLabel = groupValue is null ? "(none)" : ExpressionValues.AsText(groupValue);
                var amount = 1m;
                if (tile.Aggregate == ProjectAggregate.Sum)
                {
                    amount = 0m;
                    if (tile.Column is not null
                        && values.TryGetValue(tile.Column, out var sumValue)
                        && sumValue is not null
                        && decimal.TryParse(ExpressionValues.AsText(sumValue), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var sumNumber))
                    {
                        amount = sumNumber;
                    }
                }
                groupTotals[groupLabel] = groupTotals.GetValueOrDefault(groupLabel) + amount;
            }
            if (tile.Aggregate != ProjectAggregate.Count
                && tile.Column is not null
                && values.TryGetValue(tile.Column, out var cellValue)
                && cellValue is not null
                && decimal.TryParse(ExpressionValues.AsText(cellValue), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var number))
            {
                numbers.Add(number);
            }
        }
        if (!string.IsNullOrWhiteSpace(tile.GroupByColumn))
        {
            var grandTotal = groupTotals.Values.Sum();
            var ranked = groupTotals.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).Take(20).ToList();
            var running = 0m;
            var pareto = new List<ParetoItemDto>();
            foreach (var (label, value) in ranked)
            {
                running += value;
                var share = grandTotal == 0 ? 0 : Math.Round(value * 100m / grandTotal, 1);
                var cumulative = grandTotal == 0 ? 0 : Math.Round(running * 100m / grandTotal, 1);
                pareto.Add(new ParetoItemDto(label, value, share, cumulative));
            }
            return new DashboardTileValueDto(tile.Title, grandTotal.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), rowsUsed, isPartial, pareto);
        }
        string text;
        if (tile.Aggregate == ProjectAggregate.Count)
        {
            text = rowsUsed.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        else if (numbers.Count == 0)
        {
            text = "-";
        }
        else
        {
            var aggregateValue = tile.Aggregate switch
            {
                ProjectAggregate.Sum => numbers.Sum(),
                ProjectAggregate.Average => numbers.Average(),
                ProjectAggregate.Minimum => numbers.Min(),
                _ => numbers.Max(),
            };
            text = Math.Round(aggregateValue, 3).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
        return new DashboardTileValueDto(tile.Title, text, rowsUsed, isPartial);
    }

    /// <summary>Published, active projects that are switched on (for the tenant or for at least one plant).</summary>
    private async Task<List<CustomDefinition>> OpenProjectsAsync(CancellationToken cancellationToken)
    {
        var enabledCodes = await dbContext.CustomProjectEnablements.AsNoTracking()
            .Select(enablement => enablement.ProjectCode)
            .Distinct()
            .ToListAsync(cancellationToken);
        return await dbContext.CustomDefinitions.AsNoTracking()
            .Where(definition => definition.Kind == CustomKind.Project
                && definition.IsActive
                && definition.PublishedJson != null
                && enabledCodes.Contains(definition.Code))
            .OrderBy(definition => definition.Name)
            .ToListAsync(cancellationToken);
    }

    private async Task<(CustomDefinition Project, CustomProjectBody Body, ProjectMenuEntry Entry)> OpenEntryAsync(
        string projectCode,
        string entryKey,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Custom.Submit, cancellationToken);
        var code = Guard.Code(projectCode, "Project code");
        var project = (await OpenProjectsAsync(cancellationToken)).FirstOrDefault(candidate => candidate.Code == code)
            ?? throw new NotFoundException("Project", projectCode);
        var body = CustomJson.Read<CustomProjectBody>(project.PublishedJson!);
        var entry = body.Menu.FirstOrDefault(candidate => string.Equals(candidate.Key, entryKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException("Menu entry", entryKey);
        if (!await MayOpenAsync(entry, cancellationToken))
        {
            throw new ForbiddenException(entry.RequiredPermission ?? Permissions.Custom.Submit);
        }
        return (project, body, entry);
    }

    private async Task<bool> MayOpenAsync(ProjectMenuEntry entry, CancellationToken cancellationToken)
    {
        return string.IsNullOrWhiteSpace(entry.RequiredPermission) || await guard.HasAsync(entry.RequiredPermission, cancellationToken);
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

    private async Task<CustomDefinition> LoadProjectAsync(string projectCode, CancellationToken cancellationToken)
    {
        var code = (projectCode ?? string.Empty).Trim().ToUpperInvariant();
        return await dbContext.CustomDefinitions
            .FirstOrDefaultAsync(definition => definition.Kind == CustomKind.Project && definition.Code == code, cancellationToken)
            ?? throw new NotFoundException("Project", projectCode ?? string.Empty);
    }
}

/// <summary>What must be true before a project can be published or deployed.</summary>
internal static class ProjectChecks
{
    public static async Task<List<string>> FindProblemsAsync(IApplicationDbContext dbContext, CustomProjectBody body, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        foreach (var item in body.Items)
        {
            var definition = await dbContext.CustomDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.Code == item.Code.ToUpper(), cancellationToken);
            if (definition is null)
            {
                problems.Add($"{item.Kind} {item.Code} does not exist.");
            }
            else if (definition.PublishedJson is null)
            {
                problems.Add($"{item.Kind} {item.Code} has not been published.");
            }
            else if (!definition.IsActive)
            {
                problems.Add($"{item.Kind} {item.Code} is switched off.");
            }
            else if (definition.HasUnpublishedChanges)
            {
                problems.Add($"{item.Kind} {item.Code} has changes that are not published; the project would use the published version.");
            }
        }
        foreach (var processCode in body.Processes)
        {
            var process = await dbContext.ProcessDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Code == processCode.ToUpper(), cancellationToken);
            if (process is null)
            {
                problems.Add($"Process {processCode} does not exist.");
            }
            else if (process.ActiveVersionNumber is null)
            {
                problems.Add($"Process {processCode} has no released version.");
            }
        }
        foreach (var ruleCode in body.Rules)
        {
            if (!await dbContext.BusinessRules.AsNoTracking().AnyAsync(rule => rule.Code == ruleCode.ToUpper(), cancellationToken))
            {
                problems.Add($"Rule {ruleCode} does not exist.");
            }
        }
        foreach (var dashboard in body.Dashboards)
        {
            foreach (var tile in dashboard.Tiles)
            {
                if (!body.Items.Any(item => item.Kind == CustomKind.Table && string.Equals(item.Code, tile.Table, StringComparison.OrdinalIgnoreCase)))
                {
                    problems.Add($"Dashboard {dashboard.Code}, tile '{tile.Title}': table {tile.Table} is not part of the project.");
                }
            }
        }
        return problems;
    }
}
