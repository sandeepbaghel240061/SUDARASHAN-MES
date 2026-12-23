using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Domain.ProcessEngine;
using MES.ProcessEngine.Activities;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment.Items;

/// <summary>
/// Transports process definitions: the active released design with name, description and category. Deploying
/// creates the process when it is new, or releases a new version when the design differs. A process that has an
/// open draft here is not touched, so work in progress is never lost. Rollback makes the earlier version active again.
/// </summary>
internal sealed class ProcessDefinitionItemHandler(
    IApplicationDbContext db,
    ActivityLibrary activityLibrary) : IDeploymentItemHandler
{
    /// <summary>The name written as the editor of a deployed version, so a real person can release it (four-eyes).</summary>
    internal const string TransportEditorName = "system:gpm-transport";

    public DeploymentItemKind Kind => DeploymentItemKind.ProcessDefinition;

    private sealed record ProcessContent(
        string Code,
        string Name,
        string? Description,
        string? Category,
        bool IsTemplate,
        string GraphJson,
        int SourceVersionNumber);

    private sealed record ProcessPreviousState(
        int? ActiveVersionNumber,
        bool IsActive,
        string Name,
        string? Description,
        string? Category,
        bool IsTemplate,
        int? DeployedVersionNumber);

    public async Task<IReadOnlyList<ItemSummaryDto>> SearchAsync(string? search, int maximumCount, CancellationToken cancellationToken)
    {
        var query = db.ProcessDefinitions.AsNoTracking().Where(definition => definition.ActiveVersionNumber != null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            query = query.Where(definition => EF.Functions.Like(definition.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(definition.Name.ToUpper(), pattern, "\\"));
        }
        var definitions = await query.OrderBy(definition => definition.Code).Take(maximumCount).ToListAsync(cancellationToken);
        return definitions
            .Select(definition => new ItemSummaryDto(Kind, definition.Code, definition.Name, definition.Description))
            .ToList();
    }

    public async Task<string?> FindNameAsync(string code, CancellationToken cancellationToken)
    {
        return await db.ProcessDefinitions.AsNoTracking()
            .Where(definition => definition.Code == code)
            .Select(definition => definition.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PackageItem?> ExportAsync(string code, CancellationToken cancellationToken)
    {
        var definition = await LoadAsync(code, tracking: false, cancellationToken);
        if (definition is null)
        {
            return null;
        }
        var activeVersion = definition.ActiveVersion
            ?? throw new DomainException($"Process {code} has no released version yet; release it before it goes into a package.");
        var content = new ProcessContent(
            definition.Code,
            definition.Name,
            definition.Description,
            definition.Category,
            definition.IsTemplate,
            ProcessGraph.FromJson(activeVersion.GraphJson).ToJson(),
            activeVersion.VersionNumber);
        return new PackageItem(Kind, definition.Code, definition.Name, HashOf(content), ItemJson.Write(content));
    }

    public async Task<string?> CurrentHashAsync(string code, CancellationToken cancellationToken)
    {
        var definition = await LoadAsync(code, tracking: false, cancellationToken);
        if (definition?.ActiveVersion is not { } activeVersion)
        {
            return null;
        }
        var content = new ProcessContent(
            definition.Code,
            definition.Name,
            definition.Description,
            definition.Category,
            definition.IsTemplate,
            ProcessGraph.FromJson(activeVersion.GraphJson).ToJson(),
            activeVersion.VersionNumber);
        return HashOf(content);
    }

    public async Task<IReadOnlyList<ItemReference>> ReferencesAsync(string code, CancellationToken cancellationToken)
    {
        var definition = await LoadAsync(code, tracking: false, cancellationToken);
        var version = definition?.ActiveVersion;
        if (version is null)
        {
            return [];
        }
        var referencedCodes = ProcessGraph.FromJson(version.GraphJson).Nodes
            .Select(node => node.Setting("processCode"))
            .Where(referencedCode => !string.IsNullOrWhiteSpace(referencedCode) && !referencedCode.Contains("{{", StringComparison.Ordinal))
            .Select(referencedCode => referencedCode!.Trim().ToUpperInvariant())
            .Where(referencedCode => !string.Equals(referencedCode, code, StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();
        return referencedCodes.Select(referencedCode => new ItemReference(Kind, referencedCode)).ToList();
    }

    public async Task<IReadOnlyList<string>> DifferencesAsync(PackageItem item, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<ProcessContent>(item.ContentJson);
        var definition = await LoadAsync(item.Code, tracking: false, cancellationToken);
        if (definition?.ActiveVersion is not { } activeVersion)
        {
            return ["The process does not exist here."];
        }
        var differences = new List<string>();
        if (definition.Name != incoming.Name)
        {
            differences.Add($"Name: '{definition.Name}' becomes '{incoming.Name}'.");
        }
        if ((definition.Description ?? string.Empty) != (incoming.Description ?? string.Empty))
        {
            differences.Add("Description is different.");
        }
        if ((definition.Category ?? string.Empty) != (incoming.Category ?? string.Empty))
        {
            differences.Add($"Category: '{definition.Category}' becomes '{incoming.Category}'.");
        }
        if (definition.IsTemplate != incoming.IsTemplate)
        {
            differences.Add($"Template: {definition.IsTemplate} becomes {incoming.IsTemplate}.");
        }
        differences.AddRange(DescribeGraphDifferences(ProcessGraph.FromJson(activeVersion.GraphJson), ProcessGraph.FromJson(incoming.GraphJson)));
        return differences;
    }

    public Task<string?> CheckAsync(PackageItem item, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<ProcessContent>(item.ContentJson);
        var graph = ProcessGraph.FromJson(incoming.GraphJson);
        var errors = graph.Validate(activityLibrary)
            .Where(issue => issue.Severity == GraphIssueSeverity.Error)
            .ToList();
        if (errors.Count > 0)
        {
            var problem = $"The design has {errors.Count} error(s): " + string.Join(" ", errors.Take(3).Select(issue => issue.Message));
            return Task.FromResult<string?>(problem);
        }
        return Task.FromResult<string?>(null);
    }

    public async Task<ItemApplyResult> ApplyAsync(PackageItem item, string deployer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<ProcessContent>(item.ContentJson);
        var existing = await LoadAsync(item.Code, tracking: true, cancellationToken);
        var releaseNote = $"Deployed by the Global Process Manager (source version {incoming.SourceVersionNumber}).";
        if (existing is null)
        {
            var created = new ProcessDefinition(
                incoming.Code,
                incoming.Name,
                incoming.Description,
                incoming.Category,
                incoming.IsTemplate,
                null,
                incoming.GraphJson,
                TransportEditorName);
            created.Release(1, releaseNote, now, deployer);
            db.ProcessDefinitions.Add(created);
            return new ItemApplyResult(ItemOutcome.Created, $"Created and released version 1.", null);
        }
        if (existing.Draft is { } openDraft)
        {
            return new ItemApplyResult(
                ItemOutcome.Failed,
                $"Process {existing.Code} has an open draft (version {openDraft.VersionNumber}) here. Release or discard it, then deploy again.",
                null);
        }
        var currentHash = await CurrentHashAsync(item.Code, cancellationToken);
        if (currentHash == item.ContentHash)
        {
            return new ItemApplyResult(ItemOutcome.Unchanged, "Already the same.", null);
        }
        var previousState = new ProcessPreviousState(
            existing.ActiveVersionNumber,
            existing.IsActive,
            existing.Name,
            existing.Description,
            existing.Category,
            existing.IsTemplate,
            null);
        var draft = existing.CreateDraft(null, releaseNote, TransportEditorName);
        draft.ChangeDesign(incoming.GraphJson, releaseNote, TransportEditorName);
        existing.Update(incoming.Name, incoming.Description, incoming.Category, incoming.IsTemplate, existing.PlantId);
        existing.Release(draft.VersionNumber, releaseNote, now, deployer);
        var previousStateJson = ItemJson.Write(previousState with { DeployedVersionNumber = draft.VersionNumber });
        return new ItemApplyResult(ItemOutcome.Updated, $"Released as version {draft.VersionNumber}.", previousStateJson);
    }

    public async Task<string> RestoreAsync(string code, string? previousStateJson, string deployer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var definition = await LoadAsync(code, tracking: true, cancellationToken)
            ?? throw new DomainException($"Process {code} no longer exists here.");
        if (previousStateJson is null)
        {
            definition.SetActive(false);
            return "The deployment had created this process; it is switched off.";
        }
        var previous = ItemJson.Read<ProcessPreviousState>(previousStateJson);
        if (previous.ActiveVersionNumber is { } previousActive && definition.ActiveVersionNumber != previousActive)
        {
            var newerActive = definition.ActiveVersionNumber;
            definition.Rollback(previousActive, "Rollback of a deployment by the Global Process Manager");
            if (newerActive is { } supersededVersion && previous.DeployedVersionNumber == supersededVersion)
            {
                definition.Retire(supersededVersion, now);
            }
        }
        definition.Update(previous.Name, previous.Description, previous.Category, previous.IsTemplate, definition.PlantId);
        definition.SetActive(previous.IsActive);
        return $"Version {previous.ActiveVersionNumber} is active again.";
    }

    private async Task<ProcessDefinition?> LoadAsync(string code, bool tracking, CancellationToken cancellationToken)
    {
        var query = tracking ? db.ProcessDefinitions.AsQueryable() : db.ProcessDefinitions.AsNoTracking();
        return await query.Include(definition => definition.Versions).FirstOrDefaultAsync(definition => definition.Code == code, cancellationToken);
    }

    private static string HashOf(ProcessContent content)
    {
        var hashedContent = new { content.Name, content.Description, content.Category, content.IsTemplate, content.GraphJson };
        return ItemHash.Of(ItemJson.Write(hashedContent));
    }

    private static IEnumerable<string> DescribeGraphDifferences(ProcessGraph currentGraph, ProcessGraph incomingGraph)
    {
        var currentSteps = currentGraph.Nodes.ToDictionary(node => node.Id);
        var incomingSteps = incomingGraph.Nodes.ToDictionary(node => node.Id);
        foreach (var addedStep in incomingSteps.Values.Where(node => !currentSteps.ContainsKey(node.Id)))
        {
            yield return $"Step added: {addedStep.Name} ({addedStep.Type}).";
        }
        foreach (var removedStep in currentSteps.Values.Where(node => !incomingSteps.ContainsKey(node.Id)))
        {
            yield return $"Step removed: {removedStep.Name} ({removedStep.Type}).";
        }
        foreach (var incomingStep in incomingSteps.Values.Where(node => currentSteps.ContainsKey(node.Id)))
        {
            var currentStep = currentSteps[incomingStep.Id];
            var stepSettingsChanged = !currentStep.Settings.OrderBy(setting => setting.Key)
                .SequenceEqual(incomingStep.Settings.OrderBy(setting => setting.Key));
            if (currentStep.Name != incomingStep.Name || currentStep.Type != incomingStep.Type || stepSettingsChanged)
            {
                yield return $"Step changed: {incomingStep.Name}.";
            }
        }
        if (currentGraph.Edges.Count != incomingGraph.Edges.Count)
        {
            yield return $"Connections: {currentGraph.Edges.Count} become {incomingGraph.Edges.Count}.";
        }
    }
}
