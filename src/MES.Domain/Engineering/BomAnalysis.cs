using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

/// <summary>A BOM revision prepared for explosion: header values plus its lines.</summary>
public sealed record BomStructure(Guid BomId, Guid RevisionId, string RevisionCode, Guid ProductId, decimal BaseQuantity, Guid BaseUomId,
    decimal YieldPercent, IReadOnlyList<BomItem> Items);

public enum AlternateMode
{
    /// <summary>Only the preferred line of each alternate group is used, for the full quantity.</summary>
    PrimaryOnly = 1,
    /// <summary>Every alternate is used for its usage-probability share of the quantity (planning view).</summary>
    ByProbability = 2,
}

public sealed record ExplosionOptions(DateTimeOffset At, string? VariantAttributes = null, AlternateMode Alternates = AlternateMode.PrimaryOnly, int MaxDepth = 30);

/// <summary>One line of a multi-level explosion. <see cref="Path"/> is the chain of item numbers from the top, e.g. "10/20".</summary>
public sealed record ExplodedLine(int Level, string Path, string? ParentPath, BomItem Item, decimal RequiredQuantity, Guid? ChildBomId,
    string? ChildRevisionCode, string? Warning)
{
    public bool HasChildren => ChildBomId is not null;
}

public sealed record MaterialRequirement(Guid MaterialId, Guid UomId, decimal Quantity, bool IsMadeInHouse, int LowestLevel, bool IsCritical);

public sealed record ExplosionResult(IReadOnlyList<ExplodedLine> Lines, IReadOnlyList<MaterialRequirement> Requirements, IReadOnlyList<string> Warnings);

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
            .Where(l => !(l.Item.Category == BomItemCategory.Phantom && l.HasChildren))
            .GroupBy(l => (l.Item.MaterialId, l.Item.UomId))
            .Select(g => new MaterialRequirement(g.Key.MaterialId, g.Key.UomId, Math.Round(g.Sum(l => l.RequiredQuantity), 6),
                g.Any(l => l.HasChildren), g.Max(l => l.Level), g.Any(l => l.Item.IsCritical)))
            .OrderBy(r => r.LowestLevel).ThenBy(r => r.MaterialId)
            .ToList();
        return new ExplosionResult(lines, requirements, warnings);
    }

    /// <summary>Quantity of one line for a given parent quantity (before alternate split).</summary>
    public static decimal LineQuantity(BomItem item, decimal parentQuantity, decimal baseQuantity, decimal yieldPercent)
    {
        var scrap = 1m + item.ScrapPercent / 100m;
        if (item.IsFixedQuantity) return item.Quantity * scrap;
        return item.Quantity * (parentQuantity / baseQuantity) * scrap / (yieldPercent / 100m);
    }

    /// <summary>The lines that apply at a date for a variant, honouring alternates.</summary>
    public static IEnumerable<(BomItem Item, decimal Share)> ApplicableItems(IEnumerable<BomItem> items, ExplosionOptions options)
    {
        var valid = items.Where(i => i.IsValidAt(options.At) && VariantConditions.Matches(i.VariantCondition, options.VariantAttributes))
            .OrderBy(i => i.ItemNumber).ToList();
        foreach (var item in valid)
        {
            if (item.AlternateGroup is null) { yield return (item, 1m); continue; }
            if (options.Alternates == AlternateMode.ByProbability)
            {
                if (item.UsageProbabilityPercent > 0) yield return (item, item.UsageProbabilityPercent / 100m);
                continue;
            }
            // Primary only: the lowest priority number in the group that is valid takes the whole quantity.
            var best = valid.Where(i => i.AlternateGroup == item.AlternateGroup).OrderBy(i => i.AlternatePriority).ThenBy(i => i.ItemNumber).First();
            if (best.Id == item.Id) yield return (item, 1m);
        }
    }

    private static void Walk(BomStructure bom, decimal quantity, int level, string? parentPath, ExplosionOptions options,
        Func<Guid, BomStructure?> childOf, Func<Guid, Guid, decimal?> uomFactor, List<ExplodedLine> lines, List<string> warnings, List<Guid> stack)
    {
        if (level > options.MaxDepth)
            throw new DomainException($"The structure is deeper than {options.MaxDepth} levels at {parentPath}. Check for a recursive BOM.");

        foreach (var (item, share) in ApplicableItems(bom.Items, options))
        {
            var path = parentPath is null ? item.ItemNumber.ToString() : $"{parentPath}/{item.ItemNumber}";
            var required = Math.Round(LineQuantity(item, quantity, bom.BaseQuantity, bom.YieldPercent) * share, 6);
            var child = childOf(item.MaterialId);
            string? warning = null;

            if (child is not null && stack.Contains(child.BomId))
                throw new DomainException($"Recursive BOM: line {path} uses a component whose BOM already appears above it in the structure.");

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
                lines.Add(new ExplodedLine(level, path, parentPath, item, required, child.BomId, child.RevisionCode, null));
                stack.Add(child.BomId);
                Walk(child, required * factor.Value, level + 1, path, options, childOf, uomFactor, lines, warnings, stack);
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
    public static IReadOnlyList<ValidationIssue> Validate(BomRevision revision, BomValidationContext ctx)
    {
        var issues = new List<ValidationIssue>();
        if (revision.Items.Count == 0) issues.Add(new(IssueSeverity.Error, null, "The revision has no items."));

        foreach (var item in revision.Items.OrderBy(i => i.ItemNumber))
        {
            if (!ctx.Materials.TryGetValue(item.MaterialId, out var m))
            {
                issues.Add(new(IssueSeverity.Error, item.ItemNumber, "The component material does not exist."));
                continue;
            }
            if (item.MaterialId == ctx.ParentMaterialId)
                issues.Add(new(IssueSeverity.Error, item.ItemNumber, $"{m.Code} is the product's own material; a BOM cannot contain itself."));
            switch (m.Status)
            {
                case MaterialStatus.Obsolete: issues.Add(new(IssueSeverity.Error, item.ItemNumber, $"{m.Code} is obsolete.")); break;
                case MaterialStatus.Blocked: issues.Add(new(IssueSeverity.Error, item.ItemNumber, $"{m.Code} is blocked.")); break;
                case MaterialStatus.Draft: issues.Add(new(IssueSeverity.Warning, item.ItemNumber, $"{m.Code} is still Draft and cannot be issued until it is activated.")); break;
            }
            if (item.UomId != m.BaseUomId && ctx.UomFactor(item.UomId, m.BaseUomId) is null)
                issues.Add(new(IssueSeverity.Error, item.ItemNumber, $"The line unit cannot be converted to the base unit of {m.Code}."));
            if (item.OperationNumber is { } op && ctx.RoutingOperationNumbers is { } ops && !ops.Contains(op))
                issues.Add(new(IssueSeverity.Warning, item.ItemNumber, $"Operation {op} does not exist on the product's current routing."));
            if (item.OperationNumber is null && ctx.RoutingOperationNumbers is { Count: > 0 } && item.Category != BomItemCategory.Phantom)
                issues.Add(new(IssueSeverity.Warning, item.ItemNumber, $"{m.Code} is not mapped to a routing operation; it will be issued at the first operation."));
            foreach (var s in item.Substitutes)
            {
                if (!ctx.Materials.TryGetValue(s.MaterialId, out var sm))
                    issues.Add(new(IssueSeverity.Error, item.ItemNumber, "A substitute material does not exist."));
                else if (sm.Status is MaterialStatus.Obsolete or MaterialStatus.Blocked)
                    issues.Add(new(IssueSeverity.Warning, item.ItemNumber, $"Substitute {sm.Code} is {sm.Status}."));
            }
        }

        foreach (var group in revision.Items.Where(i => i.AlternateGroup is not null).GroupBy(i => i.AlternateGroup!))
        {
            if (group.Count() < 2)
                issues.Add(new(IssueSeverity.Warning, group.First().ItemNumber, $"Alternate group {group.Key} has only one line."));
            if (group.Count(i => i.AlternatePriority == 1) != 1)
                issues.Add(new(IssueSeverity.Error, group.First().ItemNumber, $"Alternate group {group.Key} must have exactly one line with priority 1."));
            var total = group.Sum(i => i.UsageProbabilityPercent);
            if (total != 100m)
                issues.Add(new(IssueSeverity.Warning, group.First().ItemNumber, $"Usage probabilities in alternate group {group.Key} total {total:0.##}% instead of 100%."));
        }

        foreach (var dup in revision.Items.Where(i => i.AlternateGroup is null && i.VariantCondition is null && i.ValidFrom is null && i.ValidTo is null)
                     .GroupBy(i => i.MaterialId).Where(g => g.Count() > 1))
        {
            var code = ctx.Materials.TryGetValue(dup.Key, out var m) ? m.Code : "A material";
            issues.Add(new(IssueSeverity.Warning, dup.First().ItemNumber, $"{code} appears on {dup.Count()} lines; consider combining them."));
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

public sealed record ItemDifference(ChangeKind Kind, Guid MaterialId, int? OldItemNumber, int? NewItemNumber, IReadOnlyList<FieldChange> Changes);

/// <summary>Compares the lines of two BOM revisions. Lines are matched by material and item number, then by material alone.</summary>
public static class BomComparer
{
    public static IReadOnlyList<ItemDifference> Compare(IReadOnlyCollection<BomItem> oldItems, IReadOnlyCollection<BomItem> newItems)
    {
        var result = new List<ItemDifference>();
        var unmatchedNew = newItems.OrderBy(i => i.ItemNumber).ToList();
        var pairs = new List<(BomItem Old, BomItem New)>();
        var unmatchedOld = new List<BomItem>();

        foreach (var o in oldItems.OrderBy(i => i.ItemNumber))
        {
            var match = unmatchedNew.FirstOrDefault(n => n.MaterialId == o.MaterialId && n.ItemNumber == o.ItemNumber);
            if (match is null) { unmatchedOld.Add(o); continue; }
            pairs.Add((o, match));
            unmatchedNew.Remove(match);
        }
        foreach (var o in unmatchedOld.ToList())
        {
            var match = unmatchedNew.FirstOrDefault(n => n.MaterialId == o.MaterialId);
            if (match is null) continue;
            pairs.Add((o, match));
            unmatchedNew.Remove(match);
            unmatchedOld.Remove(o);
        }

        foreach (var o in unmatchedOld) result.Add(new(ChangeKind.Removed, o.MaterialId, o.ItemNumber, null, []));
        foreach (var n in unmatchedNew) result.Add(new(ChangeKind.Added, n.MaterialId, null, n.ItemNumber, []));
        foreach (var (o, n) in pairs)
        {
            var changes = Diff(o, n);
            if (changes.Count > 0) result.Add(new(ChangeKind.Changed, n.MaterialId, o.ItemNumber, n.ItemNumber, changes));
        }
        return result.OrderBy(d => d.NewItemNumber ?? d.OldItemNumber).ToList();
    }

    private static List<FieldChange> Diff(BomItem o, BomItem n)
    {
        var list = new List<FieldChange>();
        void Check<T>(string field, T a, T b) { if (!EqualityComparer<T>.Default.Equals(a, b)) list.Add(new(field, a?.ToString(), b?.ToString())); }
        Check("Item number", o.ItemNumber, n.ItemNumber);
        Check("Quantity", o.Quantity.ToString("0.######"), n.Quantity.ToString("0.######"));
        Check("Unit", o.UomId, n.UomId);
        Check("Category", o.Category, n.Category);
        Check("Scrap %", o.ScrapPercent.ToString("0.##"), n.ScrapPercent.ToString("0.##"));
        Check("Fixed quantity", o.IsFixedQuantity, n.IsFixedQuantity);
        Check("Operation", o.OperationNumber, n.OperationNumber);
        Check("Alternate group", o.AlternateGroup, n.AlternateGroup);
        Check("Alternate priority", o.AlternatePriority, n.AlternatePriority);
        Check("Usage probability %", o.UsageProbabilityPercent.ToString("0.##"), n.UsageProbabilityPercent.ToString("0.##"));
        Check("Reference designators", o.ReferenceDesignators, n.ReferenceDesignators);
        Check("Variant condition", o.VariantCondition, n.VariantCondition);
        Check("Valid from", o.ValidFrom, n.ValidFrom);
        Check("Valid to", o.ValidTo, n.ValidTo);
        Check("Critical", o.IsCritical, n.IsCritical);
        Check("Backflushed", o.IsBackflushed, n.IsBackflushed);
        Check("Substitutes", string.Join(",", o.Substitutes.Select(s => s.MaterialId).Order()), string.Join(",", n.Substitutes.Select(s => s.MaterialId).Order()));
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
        [BomUsage.Manufacturing, BomUsage.Production, BomUsage.Assembly, BomUsage.Batch, BomUsage.Configurable, BomUsage.Engineering];

    public static (Bom Bom, BomRevision Revision)? Select(IEnumerable<Bom> boms, BomUsage usage, Guid? plantId, Guid? variantId, DateTimeOffset at)
    {
        var candidates = boms
            .Where(b => b.IsActive && (b.PlantId is null || b.PlantId == plantId) && (b.ProductVariantId is null || b.ProductVariantId == variantId))
            .Select(b => (Bom: b, Revision: b.EffectiveRevision(at)))
            .Where(x => x.Revision is not null)
            .Where(x => x.Bom.Usage == usage || FallbackOrder.Contains(x.Bom.Usage))
            .OrderBy(x => x.Bom.Usage == usage ? -1 : Array.IndexOf(FallbackOrder, x.Bom.Usage))
            .ThenByDescending(x => x.Bom.ProductVariantId is not null)
            .ThenByDescending(x => x.Bom.PlantId is not null)
            .ThenBy(x => x.Bom.Alternative)
            .FirstOrDefault();
        return candidates.Bom is null ? null : (candidates.Bom, candidates.Revision!);
    }

    public static BomStructure ToStructure(Bom bom, BomRevision revision)
        => new(bom.Id, revision.Id, revision.RevisionCode, bom.ProductId, bom.BaseQuantity, bom.BaseUomId, bom.YieldPercent, revision.Items.ToList());
}
