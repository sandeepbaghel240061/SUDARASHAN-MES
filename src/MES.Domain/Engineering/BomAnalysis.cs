using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

/// <summary>A BOM revision prepared for explosion: header values plus its lines.</summary>
public sealed record BomStructure(
    Guid BomId,
    Guid RevisionId,
    string RevisionCode,
    Guid ProductId,
    decimal BaseQuantity,
    Guid BaseUomId,
    decimal YieldPercent,
    IReadOnlyList<BomItem> Items);

public enum AlternateMode
{
    /// <summary>Only the preferred line of each alternate group is used, for the full quantity.</summary>
    PrimaryOnly = 1,
    /// <summary>Every alternate is used for its usage-probability share of the quantity (planning view).</summary>
    ByProbability = 2,
}

public sealed record ExplosionOptions(
    DateTimeOffset At,
    string? VariantAttributes = null,
    AlternateMode Alternates = AlternateMode.PrimaryOnly,
    int MaxDepth = 30);

/// <summary>One line of a multi-level explosion. <see cref="Path"/> is the chain of item numbers from the top, e.g. "10/20".</summary>
public sealed record ExplodedLine(
    int Level,
    string Path,
    string? ParentPath,
    BomItem Item,
    decimal RequiredQuantity,
    Guid? ChildBomId,
    string? ChildRevisionCode,
    string? Warning)
{
    public bool HasChildren => ChildBomId is not null;
}

public sealed record MaterialRequirement(
    Guid MaterialId,
    Guid UomId,
    decimal Quantity,
    bool IsMadeInHouse,
    int LowestLevel,
    bool IsCritical);

public sealed record ExplosionResult(
    IReadOnlyList<ExplodedLine> Lines,
    IReadOnlyList<MaterialRequirement> Requirements,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Multi-level BOM explosion with quantity calculation. For a parent quantity Q, a line needs
/// <c>quantity × Q / baseQuantity × (1 + scrap%) ÷ yield%</c> (fixed-quantity lines ignore Q and yield).
/// Phantom lines are exploded through and never become requirements themselves. Recursion is detected and
/// reported with the offending path.
/// </summary>
public static class BomExplosion
{
    /// <param name="root">The structure to explode.</param>
    /// <param name="quantity">Parent quantity, in the root's base unit.</param>
    /// <param name="childOf">Returns the structure for a component material that has its own BOM, or null.</param>
    /// <param name="uomFactor">Conversion factor between units, or null when not connected.</param>
    public static ExplosionResult Explode(BomStructure root, decimal quantity, ExplosionOptions options,
        Func<Guid, BomStructure?> childOf, Func<Guid, Guid, decimal?> uomFactor)
    {
        Guard.Positive(quantity, "Quantity");
        var lines = new List<ExplodedLine>();
        var warnings = new List<string>();
        var stack = new List<Guid> { root.BomId };
        Walk(root, quantity, 1, null, options, childOf, uomFactor, lines, warnings, stack);

        var requirements = lines
            .Where(explodedLine => !(explodedLine.Item.Category == BomItemCategory.Phantom && explodedLine.HasChildren))
            .GroupBy(explodedLine => (explodedLine.Item.MaterialId, explodedLine.Item.UomId))
            .Select(explodedLineGroup => new MaterialRequirement(
                explodedLineGroup.Key.MaterialId,
                explodedLineGroup.Key.UomId,
                Math.Round(explodedLineGroup.Sum(explodedLine => explodedLine.RequiredQuantity), 6),
                explodedLineGroup.Any(explodedLine => explodedLine.HasChildren),
                explodedLineGroup.Max(explodedLine => explodedLine.Level),
                explodedLineGroup.Any(explodedLine => explodedLine.Item.IsCritical)))
            .OrderBy(materialRequirement => materialRequirement.LowestLevel)
            .ThenBy(materialRequirement => materialRequirement.MaterialId)
            .ToList();
        return new ExplosionResult(lines, requirements, warnings);
    }

    /// <summary>Quantity of one line for a given parent quantity (before alternate split).</summary>
    public static decimal LineQuantity(BomItem item, decimal parentQuantity, decimal baseQuantity, decimal yieldPercent)
    {
        var scrap = 1m + item.ScrapPercent / 100m;
        if (item.IsFixedQuantity)
        {
            return item.Quantity * scrap;
        }
        return item.Quantity * (parentQuantity / baseQuantity) * scrap / (yieldPercent / 100m);
    }

    /// <summary>The lines that apply at a date for a variant, honouring alternates.</summary>
    public static IEnumerable<(BomItem Item, decimal Share)> ApplicableItems(
        IEnumerable<BomItem> items,
        ExplosionOptions options)
    {
        var valid = items
            .Where(bomItem => bomItem.IsValidAt(options.At)
                && VariantConditions.Matches(bomItem.VariantCondition, options.VariantAttributes))
            .OrderBy(bomItem => bomItem.ItemNumber)
            .ToList();
        foreach (var item in valid)
        {
            if (item.AlternateGroup is null)
            {
                yield return (item, 1m);
                continue;
            }
            if (options.Alternates == AlternateMode.ByProbability)
            {
                if (item.UsageProbabilityPercent > 0)
                {
                    yield return (item, item.UsageProbabilityPercent / 100m);
                }
                continue;
            }
            // Primary only: the lowest priority number in the group that is valid takes the whole quantity.
            var best = valid
                .Where(bomItem => bomItem.AlternateGroup == item.AlternateGroup)
                .OrderBy(bomItem => bomItem.AlternatePriority)
                .ThenBy(bomItem => bomItem.ItemNumber)
                .First();
            if (best.Id == item.Id)
            {
                yield return (item, 1m);
            }
        }
    }

    private static void Walk(
        BomStructure bom,
        decimal quantity,
        int level,
        string? parentPath,
        ExplosionOptions options,
        Func<Guid, BomStructure?> childOf,
        Func<Guid, Guid, decimal?> uomFactor,
        List<ExplodedLine> lines,
        List<string> warnings,
        List<Guid> stack)
    {
        if (level > options.MaxDepth)
        {
            throw new DomainException(
                $"The structure is deeper than {options.MaxDepth} levels at {parentPath}. Check for a recursive BOM.");
        }

        foreach (var (item, share) in ApplicableItems(bom.Items, options))
        {
            var path = parentPath is null ? item.ItemNumber.ToString() : $"{parentPath}/{item.ItemNumber}";
            var required = Math.Round(LineQuantity(item, quantity, bom.BaseQuantity, bom.YieldPercent) * share, 6);
            var child = childOf(item.MaterialId);
            string? warning = null;

            if (child is not null && stack.Contains(child.BomId))
            {
                throw new DomainException(
                    $"Recursive BOM: line {path} uses a component whose BOM already appears above it in the structure.");
            }

            if (child is not null)
            {
                var factor = uomFactor(item.UomId, child.BaseUomId);
                if (factor is null)
                {
                    warning = "The line unit cannot be converted to the unit of the component's BOM; the sub-structure was not exploded.";
                    warnings.Add($"Line {path}: {warning}");
                    lines.Add(new ExplodedLine(level, path, parentPath, item, required, null, null, warning));
                    continue;
                }
                lines.Add(new ExplodedLine(
                    level,
                    path,
                    parentPath,
                    item,
                    required,
                    child.BomId,
                    child.RevisionCode,
                    null));
                stack.Add(child.BomId);
                Walk(
                    child,
                    required * factor.Value,
                    level + 1,
                    path,
                    options,
                    childOf,
                    uomFactor,
                    lines,
                    warnings,
                    stack);
                stack.RemoveAt(stack.Count - 1);
                continue;
            }

            if (item.Category == BomItemCategory.Phantom)
            {
                warning = "Phantom line without an effective BOM; it is treated as a normal component.";
                warnings.Add($"Line {path}: {warning}");
            }
            lines.Add(new ExplodedLine(level, path, parentPath, item, required, null, null, warning));
        }
    }
}

public enum IssueSeverity
{
    Warning = 1,
    Error = 2,
}

public sealed record ValidationIssue(IssueSeverity Severity, int? ItemNumber, string Message);

/// <summary>Facts about a material that BOM validation needs.</summary>
public sealed record MaterialFacts(Guid Id, string Code, MaterialStatus Status, Guid BaseUomId);

/// <summary>Context for <see cref="BomValidator"/>, loaded by the application service.</summary>
public sealed record BomValidationContext(
    IReadOnlyDictionary<Guid, MaterialFacts> Materials,
    Guid? ParentMaterialId,
    IReadOnlySet<int>? RoutingOperationNumbers,
    Func<Guid, Guid, decimal?> UomFactor);

/// <summary>
/// BOM validation and manufacturing-feasibility rules. Errors block submission for review; warnings are advisory.
/// </summary>
public static class BomValidator
{
    public static IReadOnlyList<ValidationIssue> Validate(BomRevision revision, BomValidationContext context)
    {
        var issues = new List<ValidationIssue>();
        if (revision.Items.Count == 0)
        {
            issues.Add(new(IssueSeverity.Error, null, "The revision has no items."));
        }

        foreach (var item in revision.Items.OrderBy(bomItem => bomItem.ItemNumber))
        {
            if (!context.Materials.TryGetValue(item.MaterialId, out var materialFacts))
            {
                issues.Add(new(IssueSeverity.Error, item.ItemNumber, "The component material does not exist."));
                continue;
            }
            if (item.MaterialId == context.ParentMaterialId)
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    item.ItemNumber,
                    $"{materialFacts.Code} is the product's own material; a BOM cannot contain itself."));
            }
            switch (materialFacts.Status)
            {
                case MaterialStatus.Obsolete: issues.Add(new(
                    IssueSeverity.Error,
                    item.ItemNumber,
                    $"{materialFacts.Code} is obsolete."));
                break;
                case MaterialStatus.Blocked: issues.Add(new(
                    IssueSeverity.Error,
                    item.ItemNumber,
                    $"{materialFacts.Code} is blocked."));
                break;
                case MaterialStatus.Draft: issues.Add(new(
                    IssueSeverity.Warning,
                    item.ItemNumber,
                    $"{materialFacts.Code} is still Draft and cannot be issued until it is activated."));
                break;
            }
            if (item.UomId != materialFacts.BaseUomId && context.UomFactor(item.UomId, materialFacts.BaseUomId) is null)
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    item.ItemNumber,
                    $"The line unit cannot be converted to the base unit of {materialFacts.Code}."));
            }
            if (item.OperationNumber is { } operation
                && context.RoutingOperationNumbers is { } operations
                && !operations.Contains(operation))
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    item.ItemNumber,
                    $"Operation {operation} does not exist on the product's current routing."));
            }
            if (item.OperationNumber is null
                && context.RoutingOperationNumbers is { Count: > 0 }
                && item.Category != BomItemCategory.Phantom)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    item.ItemNumber,
                    $"{materialFacts.Code} is not mapped to a routing operation; it will be issued at the first operation."));
            }
            foreach (var bomItemSubstitute in item.Substitutes)
            {
                if (!context.Materials.TryGetValue(bomItemSubstitute.MaterialId, out var substituteMaterialFacts))
                {
                    issues.Add(new(IssueSeverity.Error, item.ItemNumber, "A substitute material does not exist."));
                }
                else if (substituteMaterialFacts.Status is MaterialStatus.Obsolete or MaterialStatus.Blocked)
                {
                    issues.Add(new(
                        IssueSeverity.Warning,
                        item.ItemNumber,
                        $"Substitute {substituteMaterialFacts.Code} is {substituteMaterialFacts.Status}."));
                }
            }
        }

        foreach (var group in revision.Items
            .Where(bomItem => bomItem.AlternateGroup is not null)
            .GroupBy(bomItem => bomItem.AlternateGroup!))
        {
            if (group.Count() < 2)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    group.First().ItemNumber,
                    $"Alternate group {group.Key} has only one line."));
            }
            if (group.Count(bomItem => bomItem.AlternatePriority == 1) != 1)
            {
                issues.Add(new(
                    IssueSeverity.Error,
                    group.First().ItemNumber,
                    $"Alternate group {group.Key} must have exactly one line with priority 1."));
            }
            var total = group.Sum(bomItem => bomItem.UsageProbabilityPercent);
            if (total != 100m)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    group.First().ItemNumber,
                    $"Usage probabilities in alternate group {group.Key} total {total:0.##}% instead of 100%."));
            }
        }

        foreach (var duplicate in revision.Items
            .Where(bomItem => bomItem.AlternateGroup is null
                && bomItem.VariantCondition is null
                && bomItem.ValidFrom is null
                && bomItem.ValidTo is null)
            .GroupBy(bomItem => bomItem.MaterialId)
            .Where(bomItemGroup => bomItemGroup.Count() > 1))
        {
            var code = context.Materials.TryGetValue(duplicate.Key, out var materialFacts)
                ? materialFacts.Code
                : "A material";
            issues.Add(new(
                IssueSeverity.Warning,
                duplicate.First().ItemNumber,
                $"{code} appears on {duplicate.Count()} lines; consider combining them."));
        }
        return issues;
    }
}

public enum ChangeKind
{
    Added = 1,
    Removed = 2,
    Changed = 3,
}

public sealed record FieldChange(string Field, string? Old, string? New);

public sealed record ItemDifference(
    ChangeKind Kind,
    Guid MaterialId,
    int? OldItemNumber,
    int? NewItemNumber,
    IReadOnlyList<FieldChange> Changes);

/// <summary>Compares the lines of two BOM revisions. Lines are matched by material and item number, then by material alone.</summary>
public static class BomComparer
{
    public static IReadOnlyList<ItemDifference> Compare(
        IReadOnlyCollection<BomItem> oldItems,
        IReadOnlyCollection<BomItem> newItems)
    {
        var result = new List<ItemDifference>();
        var unmatchedNew = newItems.OrderBy(bomItem => bomItem.ItemNumber).ToList();
        var pairs = new List<(BomItem Old, BomItem New)>();
        var unmatchedOld = new List<BomItem>();

        foreach (var bomItem in oldItems.OrderBy(bomItem => bomItem.ItemNumber))
        {
            var match = unmatchedNew.FirstOrDefault(existingBomItem => existingBomItem.MaterialId == bomItem.MaterialId
                && existingBomItem.ItemNumber == bomItem.ItemNumber);
            if (match is null)
            {
                unmatchedOld.Add(bomItem);
                continue;
            }
            pairs.Add((bomItem, match));
            unmatchedNew.Remove(match);
        }
        foreach (var bomItem in unmatchedOld.ToList())
        {
            var match = unmatchedNew.FirstOrDefault(
                existingBomItem => existingBomItem.MaterialId == bomItem.MaterialId);
            if (match is null)
            {
                continue;
            }
            pairs.Add((bomItem, match));
            unmatchedNew.Remove(match);
            unmatchedOld.Remove(bomItem);
        }

        foreach (var bomItem in unmatchedOld)
        {
            result.Add(new(ChangeKind.Removed, bomItem.MaterialId, bomItem.ItemNumber, null, []));
        }
        foreach (var bomItem in unmatchedNew)
        {
            result.Add(new(ChangeKind.Added, bomItem.MaterialId, null, bomItem.ItemNumber, []));
        }
        foreach (var (otherBomItem, bomItemValue) in pairs)
        {
            var changes = Diff(otherBomItem, bomItemValue);
            if (changes.Count > 0)
            {
                result.Add(new(
                    ChangeKind.Changed,
                    bomItemValue.MaterialId,
                    otherBomItem.ItemNumber,
                    bomItemValue.ItemNumber,
                    changes));
            }
        }
        return result.OrderBy(itemDifference => itemDifference.NewItemNumber ?? itemDifference.OldItemNumber).ToList();
    }

    private static List<FieldChange> Diff(BomItem bomItem, BomItem otherBomItem)
    {
        var list = new List<FieldChange>();
        void Check<T>(string field, T item, T otherItem) { if (!EqualityComparer<T>.Default.Equals(item, otherItem))
        {
            list.Add(new(field, item?.ToString(), otherItem?.ToString()));
        } }
        Check("Item number", bomItem.ItemNumber, otherBomItem.ItemNumber);
        Check("Quantity", bomItem.Quantity.ToString("0.######"), otherBomItem.Quantity.ToString("0.######"));
        Check("Unit", bomItem.UomId, otherBomItem.UomId);
        Check("Category", bomItem.Category, otherBomItem.Category);
        Check("Scrap %", bomItem.ScrapPercent.ToString("0.##"), otherBomItem.ScrapPercent.ToString("0.##"));
        Check("Fixed quantity", bomItem.IsFixedQuantity, otherBomItem.IsFixedQuantity);
        Check("Operation", bomItem.OperationNumber, otherBomItem.OperationNumber);
        Check("Alternate group", bomItem.AlternateGroup, otherBomItem.AlternateGroup);
        Check("Alternate priority", bomItem.AlternatePriority, otherBomItem.AlternatePriority);
        Check(
            "Usage probability %",
            bomItem.UsageProbabilityPercent.ToString("0.##"),
            otherBomItem.UsageProbabilityPercent.ToString("0.##"));
        Check("Reference designators", bomItem.ReferenceDesignators, otherBomItem.ReferenceDesignators);
        Check("Variant condition", bomItem.VariantCondition, otherBomItem.VariantCondition);
        Check("Valid from", bomItem.ValidFrom, otherBomItem.ValidFrom);
        Check("Valid to", bomItem.ValidTo, otherBomItem.ValidTo);
        Check("Critical", bomItem.IsCritical, otherBomItem.IsCritical);
        Check("Backflushed", bomItem.IsBackflushed, otherBomItem.IsBackflushed);
        Check(
            "Substitutes",
            string.Join(",", bomItem.Substitutes.Select(bomItemSubstitute => bomItemSubstitute.MaterialId).Order()),
            string.Join(
                ",",
                otherBomItem.Substitutes.Select(bomItemSubstitute => bomItemSubstitute.MaterialId).Order()));
        return list;
    }
}

/// <summary>
/// Chooses the BOM used for a (sub-)assembly: active, with a revision effective at the date, for the requested
/// plant or for all plants (plant-specific wins), not variant-specific unless the variant is given, preferring the
/// requested usage, then manufacturing-type usages, then the engineering BOM; the lowest alternative number wins.
/// </summary>
public static class BomSelector
{
    private static readonly BomUsage[] FallbackOrder =
        [
            BomUsage.Manufacturing,
            BomUsage.Production,
            BomUsage.Assembly,
            BomUsage.Batch,
            BomUsage.Configurable,
            BomUsage.Engineering];

    public static (Bom Bom, BomRevision Revision)? Select(
        IEnumerable<Bom> boms,
        BomUsage usage,
        Guid? plantId,
        Guid? variantId,
        DateTimeOffset at)
    {
        var candidates = boms
            .Where(bom => bom.IsActive
                && (bom.PlantId is null || bom.PlantId == plantId)
                && (bom.ProductVariantId is null || bom.ProductVariantId == variantId))
            .Select(bom => (Bom: bom, Revision: bom.EffectiveRevision(at)))
            .Where(bom => bom.Revision is not null)
            .Where(bom => bom.Bom.Usage == usage || FallbackOrder.Contains(bom.Bom.Usage))
            .OrderBy(bom => bom.Bom.Usage == usage ? -1 : Array.IndexOf(FallbackOrder, bom.Bom.Usage))
            .ThenByDescending(bom => bom.Bom.ProductVariantId is not null)
            .ThenByDescending(bom => bom.Bom.PlantId is not null)
            .ThenBy(bom => bom.Bom.Alternative)
            .FirstOrDefault();
        return candidates.Bom is null ? null : (candidates.Bom, candidates.Revision!);
    }

    public static BomStructure ToStructure(Bom bom, BomRevision revision)
    {
        return new(
            bom.Id,
            revision.Id,
            revision.RevisionCode,
            bom.ProductId,
            bom.BaseQuantity,
            bom.BaseUomId,
            bom.YieldPercent,
            revision.Items.ToList());
    }
}
