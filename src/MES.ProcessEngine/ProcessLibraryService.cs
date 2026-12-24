using System.Security.Cryptography;
using System.Text;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using MES.ProcessEngine.Activities;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ProcessEngine;

public interface IProcessLibraryService
{
    /// <summary>Finds text in the designs of all processes (step names, settings, conditions, variables, test cases).</summary>
    Task<IReadOnlyList<ProcessSearchHitDto>> SearchAsync(string text, bool includeReleasedHistory, CancellationToken cancellationToken = default);

    /// <summary>Where a process is used: callers, triggers, rules and instances. Answers "what breaks if I change this?".</summary>
    Task<ProcessWhereUsedDto> WhereUsedAsync(string processCode, CancellationToken cancellationToken = default);

    Task<ProcessPackageDto> ExportAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default);

    Task<ImportPackageResultDto> ImportAsync(ImportPackageRequest request, CancellationToken cancellationToken = default);

    /// <summary>The documentation of a design as Markdown: purpose, variables, steps in flow order, connections and tests.</summary>
    Task<string> DocumentAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default);
}

/// <summary>
/// The library side of the Process Builder: cross-process search, where-used analysis, packages for moving a
/// design between environments (import and export with a checksum) and generated documentation.
/// </summary>
internal sealed class ProcessLibraryService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ActivityLibrary library,
    MES.ProcessEngine.Custom.ICustomItemService customItems) : IProcessLibraryService
{
    private const int CurrentPackageFormatVersion = 1;
    private const int MaximumSearchHits = 300;

    // ---- search ---------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ProcessSearchHitDto>> SearchAsync(string text, bool includeReleasedHistory, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var searchText = (text ?? string.Empty).Trim();
        if (searchText.Length < 2)
        {
            throw new DomainException("Type at least 2 characters to search.");
        }
        var definitions = await dbContext.ProcessDefinitions.AsNoTracking()
            .Include(definition => definition.Versions)
            .OrderBy(definition => definition.Code)
            .Take(1000)
            .ToListAsync(cancellationToken);

        var hits = new List<ProcessSearchHitDto>();
        foreach (var definition in definitions)
        {
            foreach (var version in VersionsToSearch(definition, includeReleasedHistory))
            {
                var graph = version.Graph();
                SearchGraph(definition, version, graph, searchText, hits);
                if (hits.Count >= MaximumSearchHits)
                {
                    return hits.Take(MaximumSearchHits).ToList();
                }
            }
        }
        return hits;
    }

    private static IEnumerable<ProcessDefinitionVersion> VersionsToSearch(ProcessDefinition definition, bool includeReleasedHistory)
    {
        if (includeReleasedHistory)
        {
            return definition.Versions.OrderByDescending(version => version.VersionNumber);
        }
        // Without history: the draft being designed and the active version.
        var current = new List<ProcessDefinitionVersion>();
        if (definition.Draft is { } draft)
        {
            current.Add(draft);
        }
        if (definition.ActiveVersion is { } active)
        {
            current.Add(active);
        }
        if (current.Count == 0)
        {
            current.Add(definition.Versions.OrderByDescending(version => version.VersionNumber).First());
        }
        return current;
    }

    private static void SearchGraph(
        ProcessDefinition definition,
        ProcessDefinitionVersion version,
        ProcessGraph graph,
        string searchText,
        List<ProcessSearchHitDto> hits)
    {
        void AddHit(string? nodeId, string? nodeName, string matchedIn, string value)
        {
            hits.Add(new ProcessSearchHitDto(
                definition.Code,
                definition.Name,
                version.VersionNumber,
                version.Status,
                nodeId,
                nodeName,
                matchedIn,
                Snippet(value, searchText)));
        }

        foreach (var node in graph.Nodes)
        {
            if (Contains(node.Name, searchText))
            {
                AddHit(node.Id, node.Name, "Step name", node.Name);
            }
            if (Contains(node.Type, searchText))
            {
                AddHit(node.Id, node.Name, "Step type", node.Type);
            }
            foreach (var (settingName, settingValue) in node.Settings)
            {
                if (Contains(settingValue, searchText))
                {
                    AddHit(node.Id, node.Name, $"Setting: {settingName}", settingValue);
                }
            }
        }
        foreach (var edge in graph.Edges)
        {
            if (Contains(edge.Condition, searchText))
            {
                AddHit(edge.From, graph.FindNode(edge.From)?.Name, "Connection condition", edge.Condition!);
            }
        }
        foreach (var variable in graph.Variables)
        {
            if (Contains(variable.Name, searchText) || Contains(variable.Description, searchText) || Contains(variable.DefaultValue, searchText))
            {
                AddHit(null, null, "Variable", $"{variable.Name} ({variable.Type})");
            }
        }
        foreach (var testCase in graph.TestCases)
        {
            if (Contains(testCase.Name, searchText) || Contains(testCase.Description, searchText))
            {
                AddHit(null, null, "Test case", testCase.Name);
            }
        }
    }

    private static bool Contains(string? value, string searchText)
    {
        return value is not null && value.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    private static string Snippet(string value, string searchText)
    {
        var singleLine = value.Replace('\r', ' ').Replace('\n', ' ');
        var matchIndex = singleLine.IndexOf(searchText, StringComparison.OrdinalIgnoreCase);
        var start = Math.Max(0, matchIndex - 40);
        var length = Math.Min(singleLine.Length - start, 120);
        return (start > 0 ? "…" : string.Empty) + singleLine.Substring(start, length) + (start + length < singleLine.Length ? "…" : string.Empty);
    }

    // ---- where used -----------------------------------------------------------------------------

    public async Task<ProcessWhereUsedDto> WhereUsedAsync(string processCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var code = (processCode ?? string.Empty).Trim().ToUpperInvariant();
        var definition = await dbContext.ProcessDefinitions.AsNoTracking()
            .Include(candidate => candidate.Versions)
            .FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken)
            ?? throw new NotFoundException("Process", processCode ?? string.Empty);

        var callers = new List<ProcessUsageDto>();
        var allDefinitions = await dbContext.ProcessDefinitions.AsNoTracking()
            .Include(candidate => candidate.Versions)
            .Where(candidate => candidate.Id != definition.Id)
            .OrderBy(candidate => candidate.Code)
            .Take(1000)
            .ToListAsync(cancellationToken);
        foreach (var otherDefinition in allDefinitions)
        {
            foreach (var version in VersionsToSearch(otherDefinition, includeReleasedHistory: false))
            {
                foreach (var node in version.Graph().Nodes.Where(node => node.Type == ActivityTypes.Subprocess))
                {
                    if (string.Equals(node.Setting("processCode"), code, StringComparison.OrdinalIgnoreCase))
                    {
                        callers.Add(new ProcessUsageDto(
                            otherDefinition.Code,
                            otherDefinition.Name,
                            version.VersionNumber,
                            version.Status,
                            node.Id,
                            node.Name));
                    }
                }
            }
        }

        var newestGraph = PickVersion(definition, null).Graph();
        var calledCodes = newestGraph.Nodes
            .Where(node => node.Type == ActivityTypes.Subprocess)
            .Select(node => node.Setting("processCode"))
            .Where(calledCode => calledCode is not null)
            .Select(calledCode => calledCode!.ToUpperInvariant())
            .Distinct()
            .OrderBy(calledCode => calledCode)
            .ToList();

        var triggers = await dbContext.ProcessTriggers.AsNoTracking()
            .Where(trigger => trigger.ProcessDefinitionId == definition.Id)
            .ToListAsync(cancellationToken);
        var rules = await dbContext.BusinessRules.AsNoTracking()
            .Where(rule => rule.Action == RuleAction.StartProcess && rule.ActionTarget == code)
            .OrderBy(rule => rule.Code)
            .ToListAsync(cancellationToken);
        var totalInstances = await dbContext.ProcessInstances.AsNoTracking()
            .CountAsync(instance => instance.ProcessDefinitionId == definition.Id, cancellationToken);
        var runningInstances = await dbContext.ProcessInstances.AsNoTracking()
            .CountAsync(
                instance => instance.ProcessDefinitionId == definition.Id
                    && (instance.Status == ProcessInstanceStatus.Running || instance.Status == ProcessInstanceStatus.Waiting),
                cancellationToken);

        return new ProcessWhereUsedDto(
            code,
            callers,
            calledCodes,
            triggers.Select(trigger => new ProcessTriggerUsageDto(trigger.Id, trigger.Kind, trigger.IsActive, trigger.EventName)).ToList(),
            rules.Select(rule => new ProcessRuleUsageDto(rule.Code, rule.Name, rule.Status, rule.TriggerPoint)).ToList(),
            runningInstances,
            totalInstances);
    }

    // ---- packages -------------------------------------------------------------------------------

    public async Task<ProcessPackageDto> ExportAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var definition = await LoadAsync(processCode, cancellationToken);
        var version = PickVersion(definition, versionNumber);
        var graph = version.Graph();
        var graphJson = graph.ToJson();
        var requiredProcesses = graph.Nodes
            .Where(node => node.Type == ActivityTypes.Subprocess)
            .Select(node => node.Setting("processCode"))
            .Where(requiredCode => requiredCode is not null)
            .Select(requiredCode => requiredCode!.ToUpperInvariant())
            .Distinct()
            .OrderBy(requiredCode => requiredCode)
            .ToList();
        var packagedCustomItems = await CollectCustomItemsAsync(definition, graph, cancellationToken);
        return new ProcessPackageDto(
            CurrentPackageFormatVersion,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.Category,
            definition.IsTemplate,
            graphJson,
            version.VersionNumber,
            version.ChangeNote,
            guard.ActorName,
            clock.UtcNow,
            requiredProcesses,
            ChecksumOf(graphJson),
            packagedCustomItems,
            packagedCustomItems.Count == 0 ? null : ChecksumOfCustomItems(packagedCustomItems));
    }

    public async Task<ImportPackageResultDto> ImportAsync(ImportPackageRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var package = request.Package ?? throw new DomainException("The package is empty.");
        if (package.FormatVersion is < 1 or > CurrentPackageFormatVersion)
        {
            throw new DomainException($"Package format {package.FormatVersion} is not supported (this builder reads format {CurrentPackageFormatVersion}).");
        }
        if (string.IsNullOrWhiteSpace(package.GraphJson))
        {
            throw new DomainException("The package has no process design.");
        }
        var graph = ProcessGraph.FromJson(package.GraphJson);
        var normalizedJson = graph.ToJson();
        if (!string.Equals(ChecksumOf(normalizedJson), package.Checksum, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The package was changed after it was exported (checksum does not match). Export it again.");
        }

        var packagedItems = package.CustomItems ?? [];
        if (packagedItems.Count > 0
            && !string.Equals(ChecksumOfCustomItems(packagedItems), package.CustomItemsChecksum, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The custom items of the package were changed after it was exported (checksum does not match). Export it again.");
        }
        var importedCustomItems = await ImportCustomItemsAsync(packagedItems, cancellationToken);

        var issues = graph.Validate(library)
            .Select(issue => new GraphIssueDto(issue.Severity.ToString(), issue.NodeId, issue.Message))
            .ToList();
        var requiredCodes = graph.Nodes
            .Where(node => node.Type == ActivityTypes.Subprocess)
            .Select(node => node.Setting("processCode"))
            .Where(requiredCode => requiredCode is not null)
            .Select(requiredCode => requiredCode!.ToUpperInvariant())
            .Distinct()
            .ToList();
        var existingCodes = await dbContext.ProcessDefinitions.AsNoTracking()
            .Where(candidate => requiredCodes.Contains(candidate.Code))
            .Select(candidate => candidate.Code)
            .ToListAsync(cancellationToken);
        var missingProcesses = requiredCodes.Except(existingCodes).OrderBy(missingCode => missingCode).ToList();

        var targetCode = Guard.Code(string.IsNullOrWhiteSpace(request.NewCode) ? package.Code : request.NewCode, "Process code");
        var existing = await dbContext.ProcessDefinitions
            .Include(candidate => candidate.Versions)
            .FirstOrDefaultAsync(candidate => candidate.Code == targetCode, cancellationToken);
        var importNote = $"Imported from package {package.Code} version {package.SourceVersionNumber} (exported by {package.ExportedBy})";

        if (existing is null)
        {
            var created = new ProcessDefinition(
                targetCode,
                Guard.Required(package.Name, "Name"),
                package.Description,
                package.Category,
                package.IsTemplate,
                null,
                normalizedJson,
                guard.ActorName);
            dbContext.ProcessDefinitions.Add(created);
            audit.Record(AuditAction.BusinessEvent, nameof(ProcessDefinition), created.Id.ToString(), $"Process {targetCode} imported from a package");
            await dbContext.SaveChangesAsync(cancellationToken);
            return new ImportPackageResultDto(targetCode, true, 1, missingProcesses, issues, importedCustomItems);
        }

        // The process exists: the package becomes a new draft version (one draft at a time).
        if (!string.IsNullOrWhiteSpace(request.NewCode))
        {
            throw new ConflictException($"A process with code {targetCode} already exists.");
        }
        if (existing.Draft is not null)
        {
            throw new ConflictException($"Process {targetCode} already has draft version {existing.Draft.VersionNumber}; release or discard it before importing.");
        }
        var draft = existing.CreateDraft(null, importNote, guard.ActorName);
        draft.ChangeDesign(normalizedJson, importNote, guard.ActorName);
        existing.Update(existing.Name, existing.Description, existing.Category, existing.IsTemplate, existing.PlantId);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessDefinition), existing.Id.ToString(), $"Process {targetCode}: package imported as draft version {draft.VersionNumber}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ImportPackageResultDto(targetCode, false, draft.VersionNumber, missingProcesses, issues, importedCustomItems);
    }

    // ---- custom items in packages -----------------------------------------------------------------

    /// <summary>
    /// The published custom items a process needs: the operations its steps use, the tables and functions those
    /// operations use, and the forms that start the process (with their tables). Only published definitions travel.
    /// </summary>
    private async Task<List<MES.ProcessEngine.Custom.CustomItemPackageDto>> CollectCustomItemsAsync(
        ProcessDefinition definition,
        ProcessGraph graph,
        CancellationToken cancellationToken)
    {
        var allItems = await dbContext.CustomDefinitions.AsNoTracking()
            .Where(item => item.PublishedJson != null)
            .ToListAsync(cancellationToken);
        var collected = new Dictionary<string, CustomDefinition>(StringComparer.OrdinalIgnoreCase);

        void Add(CustomKind kind, string? code)
        {
            if (code is null)
            {
                return;
            }
            var item = allItems.FirstOrDefault(candidate => candidate.Kind == kind && string.Equals(candidate.Code, code, StringComparison.OrdinalIgnoreCase));
            if (item is not null)
            {
                collected[$"{kind}:{item.Code}"] = item;
            }
        }

        foreach (var node in graph.Nodes.Where(node => node.Type == ActivityTypes.CustomOperation))
        {
            Add(CustomKind.Operation, node.Setting("operationCode"));
        }
        foreach (var form in allItems.Where(item => item.Kind == CustomKind.Form))
        {
            var formBody = MES.ProcessEngine.Custom.CustomJson.Read<MES.ProcessEngine.Custom.CustomFormBody>(form.PublishedJson!);
            if (formBody.SubmitKind == MES.ProcessEngine.Custom.CustomFormSubmitKind.Process
                && string.Equals(formBody.SubmitTarget, definition.Code, StringComparison.OrdinalIgnoreCase))
            {
                Add(CustomKind.Form, form.Code);
            }
        }
        foreach (var form in collected.Values.Where(item => item.Kind == CustomKind.Form).ToList())
        {
            var formBody = MES.ProcessEngine.Custom.CustomJson.Read<MES.ProcessEngine.Custom.CustomFormBody>(form.PublishedJson!);
            if (formBody.SubmitKind == MES.ProcessEngine.Custom.CustomFormSubmitKind.Table)
            {
                Add(CustomKind.Table, formBody.SubmitTarget);
            }
        }
        foreach (var operation in collected.Values.Where(item => item.Kind == CustomKind.Operation).ToList())
        {
            var operationBody = MES.ProcessEngine.Custom.CustomJson.Read<MES.ProcessEngine.Custom.CustomOperationBody>(operation.PublishedJson!);
            foreach (var action in operationBody.Actions)
            {
                switch (action.Type)
                {
                    case MES.ProcessEngine.Custom.CustomActionType.TableInsert:
                    case MES.ProcessEngine.Custom.CustomActionType.TableUpdate:
                    case MES.ProcessEngine.Custom.CustomActionType.TableFind:
                        Add(CustomKind.Table, action.Target);
                        break;
                    case MES.ProcessEngine.Custom.CustomActionType.CallFunction:
                        Add(CustomKind.Function, action.Target);
                        break;
                }
            }
        }
        return collected.Values
            .OrderBy(item => item.Kind)
            .ThenBy(item => item.Code, StringComparer.Ordinal)
            .Select(item => new MES.ProcessEngine.Custom.CustomItemPackageDto(item.Kind, item.Code, item.Name, item.Description, item.PublishedJson!))
            .ToList();
    }

    /// <summary>Saves the packaged items as drafts (tables and functions first, forms last); a second person publishes them.</summary>
    private async Task<List<string>> ImportCustomItemsAsync(
        IReadOnlyList<MES.ProcessEngine.Custom.CustomItemPackageDto> packagedItems,
        CancellationToken cancellationToken)
    {
        var imported = new List<string>();
        foreach (var item in packagedItems.OrderBy(item => item.Kind switch
        {
            CustomKind.Table => 0,
            CustomKind.Function => 1,
            CustomKind.Operation => 2,
            _ => 3,
        }))
        {
            var normalizedBody = MES.ProcessEngine.Custom.CustomValidation.Normalize(item.Kind, item.BodyJson);
            var existing = await dbContext.CustomDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.Code == item.Code.ToUpper(), cancellationToken);
            if (existing is not null && existing.DraftJson == normalizedBody)
            {
                continue;
            }
            await customItems.SaveAsync(
                item.Kind,
                item.Code,
                new MES.ProcessEngine.Custom.SaveCustomItemRequest(item.Name, item.Description, normalizedBody),
                cancellationToken);
            imported.Add($"{item.Kind} {item.Code}");
        }
        return imported;
    }

    private static string ChecksumOfCustomItems(IReadOnlyList<MES.ProcessEngine.Custom.CustomItemPackageDto> packagedItems)
    {
        var canonicalText = string.Join(
            "\n",
            packagedItems
                .OrderBy(item => item.Kind)
                .ThenBy(item => item.Code, StringComparer.Ordinal)
                .Select(item => $"{item.Kind}|{item.Code}|{item.BodyJson}"));
        return ChecksumOf(canonicalText);
    }

    // ---- documentation --------------------------------------------------------------------------

    public async Task<string> DocumentAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var definition = await LoadAsync(processCode, cancellationToken);
        var version = PickVersion(definition, versionNumber);
        var graph = version.Graph();
        return ProcessDocumentation.Build(definition, version, graph, library);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<ProcessDefinition> LoadAsync(string processCode, CancellationToken cancellationToken)
    {
        var code = (processCode ?? string.Empty).Trim().ToUpperInvariant();
        return await dbContext.ProcessDefinitions.AsNoTracking()
            .Include(definition => definition.Versions)
            .FirstOrDefaultAsync(definition => definition.Code == code, cancellationToken)
            ?? throw new NotFoundException("Process", processCode ?? string.Empty);
    }

    private static ProcessDefinitionVersion PickVersion(ProcessDefinition definition, int? versionNumber)
    {
        if (versionNumber is { } number)
        {
            return definition.GetVersion(number);
        }
        return definition.Draft ?? definition.ActiveVersion ?? definition.Versions.OrderByDescending(version => version.VersionNumber).First();
    }

    private static string ChecksumOf(string graphJson)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(graphJson));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
