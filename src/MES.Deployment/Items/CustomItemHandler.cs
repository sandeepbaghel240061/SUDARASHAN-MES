using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.Deployment;
using MES.ProcessEngine.Custom;
using MES.ProcessEngine.Custom.Projects;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment.Items;

/// <summary>
/// Transports custom tables, functions, operations, forms and whole projects made in the Process Builder. The code
/// of an item is KIND/CODE (for example TABLE/ASM-BUILDS). Only the published definition is transported; rows of
/// custom tables stay where they are. Deploying publishes the definition here: the person who deployed it counts as
/// the second person, because the definition was changed by the transport. A draft that someone was editing here is
/// replaced by the deployed definition. A project is never switched on by a deployment: each site switches it on.
/// </summary>
internal sealed class CustomItemHandler(IApplicationDbContext db) : IDeploymentItemHandler
{
    internal const string TransportEditorName = "system:gpm-transport";

    public DeploymentItemKind Kind => DeploymentItemKind.CustomItem;

    private sealed record CustomContent(CustomKind CustomKind, string Code, string Name, string? Description, string BodyJson);

    private sealed record CustomPreviousState(string Name, string? Description, string PublishedJson, bool IsActive);

    public static string CodeOf(CustomKind kind, string code) => $"{kind.ToString().ToUpperInvariant()}/{code.ToUpperInvariant()}";

    private static (CustomKind Kind, string Code) Parse(string code)
    {
        var separatorIndex = code.IndexOf('/');
        if (separatorIndex <= 0 || !Enum.TryParse<CustomKind>(code[..separatorIndex], ignoreCase: true, out var kind))
        {
            throw new DomainException($"'{code}' is not a custom item code (use KIND/CODE, for example TABLE/ASM-BUILDS).");
        }
        return (kind, code[(separatorIndex + 1)..].ToUpperInvariant());
    }

    private async Task<CustomDefinition?> FindAsync(string code, bool tracking, CancellationToken cancellationToken)
    {
        var (kind, itemCode) = Parse(code);
        var query = tracking ? db.CustomDefinitions.AsQueryable() : db.CustomDefinitions.AsNoTracking();
        return await query.FirstOrDefaultAsync(definition => definition.Kind == kind && definition.Code == itemCode, cancellationToken);
    }

    public async Task<IReadOnlyList<ItemSummaryDto>> SearchAsync(string? search, int maximumCount, CancellationToken cancellationToken)
    {
        var query = db.CustomDefinitions.AsNoTracking().Where(definition => definition.PublishedJson != null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            query = query.Where(definition => EF.Functions.Like(definition.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(definition.Name.ToUpper(), pattern, "\\"));
        }
        var definitions = await query.OrderBy(definition => definition.Kind).ThenBy(definition => definition.Code).Take(maximumCount).ToListAsync(cancellationToken);
        return definitions
            .Select(definition => new ItemSummaryDto(Kind, CodeOf(definition.Kind, definition.Code), definition.Name, definition.Description))
            .ToList();
    }

    public async Task<string?> FindNameAsync(string code, CancellationToken cancellationToken)
    {
        return (await FindAsync(code, tracking: false, cancellationToken))?.Name;
    }

    public async Task<PackageItem?> ExportAsync(string code, CancellationToken cancellationToken)
    {
        var definition = await FindAsync(code, tracking: false, cancellationToken);
        if (definition is null)
        {
            return null;
        }
        if (definition.PublishedJson is null)
        {
            throw new DomainException($"{definition.Kind} {definition.Code} has not been published; only published custom items can be deployed.");
        }
        var content = new CustomContent(definition.Kind, definition.Code, definition.Name, definition.Description, definition.PublishedJson);
        return new PackageItem(Kind, CodeOf(definition.Kind, definition.Code), definition.Name, HashOf(content), ItemJson.Write(content));
    }

    public async Task<string?> CurrentHashAsync(string code, CancellationToken cancellationToken)
    {
        var definition = await FindAsync(code, tracking: false, cancellationToken);
        if (definition?.PublishedJson is null)
        {
            return null;
        }
        return HashOf(new CustomContent(definition.Kind, definition.Code, definition.Name, definition.Description, definition.PublishedJson));
    }

    public async Task<IReadOnlyList<ItemReference>> ReferencesAsync(string code, CancellationToken cancellationToken)
    {
        var definition = await FindAsync(code, tracking: false, cancellationToken);
        if (definition?.PublishedJson is null)
        {
            return [];
        }
        var references = new List<ItemReference>();
        void AddCustom(CustomKind kind, string? itemCode)
        {
            if (!string.IsNullOrWhiteSpace(itemCode))
            {
                references.Add(new ItemReference(Kind, CodeOf(kind, itemCode)));
            }
        }
        switch (definition.Kind)
        {
            case CustomKind.Form:
                var form = CustomJson.Read<CustomFormBody>(definition.PublishedJson);
                if (form.SubmitKind == CustomFormSubmitKind.Table)
                {
                    AddCustom(CustomKind.Table, form.SubmitTarget);
                }
                else if (form.SubmitKind == CustomFormSubmitKind.Process && !string.IsNullOrWhiteSpace(form.SubmitTarget))
                {
                    references.Add(new ItemReference(DeploymentItemKind.ProcessDefinition, form.SubmitTarget.Trim().ToUpperInvariant()));
                }
                break;
            case CustomKind.Operation:
                foreach (var action in CustomJson.Read<CustomOperationBody>(definition.PublishedJson).Actions)
                {
                    if (action.Type is CustomActionType.TableInsert or CustomActionType.TableUpdate or CustomActionType.TableFind)
                    {
                        AddCustom(CustomKind.Table, action.Target);
                    }
                    else if (action.Type == CustomActionType.CallFunction)
                    {
                        AddCustom(CustomKind.Function, action.Target);
                    }
                }
                break;
            case CustomKind.Project:
                var project = CustomJson.Read<CustomProjectBody>(definition.PublishedJson);
                foreach (var item in project.Items)
                {
                    AddCustom(item.Kind, item.Code);
                }
                references.AddRange(project.Processes.Select(processCode => new ItemReference(DeploymentItemKind.ProcessDefinition, processCode.ToUpperInvariant())));
                references.AddRange(project.Rules.Select(ruleCode => new ItemReference(DeploymentItemKind.BusinessRule, ruleCode.ToUpperInvariant())));
                break;
        }
        return references;
    }

    public async Task<IReadOnlyList<string>> DifferencesAsync(PackageItem item, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<CustomContent>(item.ContentJson);
        var existing = await FindAsync(item.Code, tracking: false, cancellationToken);
        if (existing?.PublishedJson is null)
        {
            return ["The item does not exist here (or is not published)."];
        }
        var differences = new List<string>();
        if (existing.Name != incoming.Name)
        {
            differences.Add($"Name: '{existing.Name}' becomes '{incoming.Name}'.");
        }
        if (existing.PublishedJson != incoming.BodyJson)
        {
            differences.Add("The definition changes.");
        }
        return differences;
    }

    public async Task<string?> CheckAsync(PackageItem item, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<CustomContent>(item.ContentJson);
        try
        {
            CustomValidation.Normalize(incoming.CustomKind, incoming.BodyJson);
            var existing = await FindAsync(item.Code, tracking: false, cancellationToken);
            if (incoming.CustomKind == CustomKind.Table && existing?.PublishedJson is not null)
            {
                var hasRows = await db.CustomTableRows.AnyAsync(row => row.CustomTableId == existing.Id, cancellationToken);
                if (hasRows)
                {
                    CustomValidation.CheckTableChangeKeepsRows(
                        CustomJson.Read<CustomTableBody>(existing.PublishedJson),
                        CustomJson.Read<CustomTableBody>(incoming.BodyJson));
                }
            }
        }
        catch (DomainException exception)
        {
            return exception.Message;
        }
        return null;
    }

    public async Task<ItemApplyResult> ApplyAsync(PackageItem item, string deployer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<CustomContent>(item.ContentJson);
        var normalizedBody = CustomValidation.Normalize(incoming.CustomKind, incoming.BodyJson);
        var existing = await FindAsync(item.Code, tracking: true, cancellationToken);
        if (existing is null)
        {
            var created = new CustomDefinition(incoming.CustomKind, incoming.Code, incoming.Name, incoming.Description, normalizedBody, TransportEditorName);
            created.Publish(deployer, now);
            db.CustomDefinitions.Add(created);
            return new ItemApplyResult(ItemOutcome.Created, "Created and published.", null);
        }
        if (existing.PublishedJson == normalizedBody && existing.Name == incoming.Name && existing.IsActive)
        {
            return new ItemApplyResult(ItemOutcome.Unchanged, "Already the same.", null);
        }
        var previousState = existing.PublishedJson is null
            ? null
            : ItemJson.Write(new CustomPreviousState(existing.Name, existing.Description, existing.PublishedJson, existing.IsActive));
        existing.ChangeDraft(incoming.Name, incoming.Description, normalizedBody, TransportEditorName);
        existing.Publish(deployer, now);
        existing.SetActive(true);
        return new ItemApplyResult(ItemOutcome.Updated, $"Published as revision {existing.PublishedRevision}.", previousState);
    }

    public async Task<string> RestoreAsync(string code, string? previousStateJson, string deployer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var definition = await FindAsync(code, tracking: true, cancellationToken)
            ?? throw new DomainException($"{code} no longer exists here.");
        if (previousStateJson is null)
        {
            definition.SetActive(false);
            return "The deployment had created this item; it is switched off.";
        }
        var previous = ItemJson.Read<CustomPreviousState>(previousStateJson);
        definition.ChangeDraft(previous.Name, previous.Description, previous.PublishedJson, TransportEditorName);
        definition.Publish(deployer, now);
        definition.SetActive(previous.IsActive);
        return "Restored to the earlier published definition.";
    }

    private static string HashOf(CustomContent content)
    {
        return ItemHash.Of(ItemJson.Write(new { content.CustomKind, content.Code, content.Name, content.BodyJson }));
    }
}
