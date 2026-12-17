using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

/// <summary>Purpose of a bill of materials (spec section 6, "BOM types").</summary>
public enum BomUsage
{
    /// <summary>EBOM: the product structure as designed.</summary>
    Engineering = 1,
    /// <summary>MBOM: the structure as built, usually derived from the EBOM.</summary>
    Manufacturing = 2,
    Production = 3,
    Assembly = 4,
    /// <summary>Recipe-style BOM for batch / process manufacturing; quantities refer to the batch size.</summary>
    Batch = 5,
    Packaging = 6,
    Service = 7,
    /// <summary>Super BOM with option-dependent items (see <see cref="BomItem.VariantCondition"/>).</summary>
    Configurable = 8,
}

/// <summary>How a BOM line is treated when the structure is exploded.</summary>
public enum BomItemCategory
{
    /// <summary>A stocked component, issued to production.</summary>
    Stock = 1,
    /// <summary>A transient sub-assembly: exploded through, never stocked or issued itself.</summary>
    Phantom = 2,
    /// <summary>Procured directly for the order; not stocked.</summary>
    NonStock = 3,
    /// <summary>Supplied by the customer or a third party; listed, not costed.</summary>
    Supplied = 4,
}

/// <summary>
/// Bill of materials header (aggregate root). A product can have several BOMs, distinguished by usage,
/// plant, variant and alternative number (1 = primary, 2+ = alternate BOMs). Each BOM owns controlled revisions,
/// and each revision owns its item lines. Multi-level structures are formed when a component material is the
/// inventory material of another product that has its own BOM.
/// </summary>
public class Bom : TenantEntity
{
    private readonly List<BomRevision> _revisions = [];

    private Bom() { }

    public Bom(
        Guid productId,
        BomUsage usage,
        Guid? plantId,
        Guid? productVariantId,
        int alternative,
        string name,
        string? description,
        decimal baseQuantity,
        Guid baseUomId,
        decimal yieldPercent)
    {
        ProductId = productId;
        Usage = usage;
        PlantId = plantId;
        ProductVariantId = productVariantId;
        Alternative = alternative is >= 1 and <= 99
            ? alternative
            : throw new DomainException("Alternative must be between 1 and 99.");
        Update(name, description, baseQuantity, baseUomId, yieldPercent);
    }

    public Guid ProductId { get; private set; }
    public BomUsage Usage { get; private set; }
    /// <summary>Plant-specific BOM; null means valid for every plant.</summary>
    public Guid? PlantId { get; private set; }
    /// <summary>Variant BOM; null means valid for every variant of the product.</summary>
    public Guid? ProductVariantId { get; private set; }
    /// <summary>1 is the primary BOM; 2 and up are alternate BOMs for the same scope.</summary>
    public int Alternative { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    /// <summary>The quantity of the parent that the item quantities produce (e.g. 1 EA, or a 500 KG batch).</summary>
    public decimal BaseQuantity { get; private set; }
    public Guid BaseUomId { get; private set; }
    /// <summary>Expected good output in percent (100 = no loss). Requirements are divided by the yield.</summary>
    public decimal YieldPercent { get; private set; }
    public bool IsActive { get; private set; } = true;
    /// <summary>For an MBOM derived from an EBOM, the source BOM.</summary>
    public Guid? DerivedFromBomId { get; private set; }

    public IReadOnlyCollection<BomRevision> Revisions => _revisions;

    public void Update(string name, string? description, decimal baseQuantity, Guid baseUomId, decimal yieldPercent)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        BaseQuantity = Guard.Positive(baseQuantity, "Base quantity");
        BaseUomId = baseUomId;
        if (yieldPercent is <= 0 or > 100)
        {
            throw new DomainException("Yield must be greater than 0 and at most 100 percent.");
        }
        YieldPercent = yieldPercent;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    /// <summary>Records the engineering BOM this BOM was derived from.</summary>
    public void MarkDerivedFrom(Guid sourceBomId)
    {
        if (sourceBomId == Id)
        {
            throw new DomainException("A BOM cannot be derived from itself.");
        }
        DerivedFromBomId = sourceBomId;
    }

    public BomRevision? EffectiveRevision(DateTimeOffset at) => RevisionRules.EffectiveAt(_revisions, at);

    public BomRevision? OpenRevision => _revisions.FirstOrDefault(
        bomRevision => bomRevision.Status is RevisionStatus.Draft or RevisionStatus.InReview);

    public BomRevision GetRevision(Guid revisionId)
    {
        return _revisions.FirstOrDefault(bomRevision => bomRevision.Id == revisionId)
            ?? throw new DomainException("Revision not found on this BOM.");
    }

    /// <summary>Creates a Draft revision, optionally copying the lines of an existing revision.</summary>
    public BomRevision AddRevision(
        string revisionCode,
        string? changeDescription,
        DateTimeOffset? effectiveFrom,
        Guid? copyFromRevisionId)
    {
        RevisionRules.EnsureCanAdd(_revisions, revisionCode, $"BOM {Name}");
        var revision = new BomRevision(Id, revisionCode, changeDescription, effectiveFrom);
        if (copyFromRevisionId is { } sourceId)
        {
            var source = GetRevision(sourceId);
            revision.CopyItemsFrom(source);
            revision.SourceRevisionId = source.Id;
        }
        _revisions.Add(revision);
        return revision;
    }

    public void ReleaseRevision(
        Guid revisionId,
        string approver,
        DateTimeOffset now,
        string? comment,
        bool viaChangeOrder = false,
        DateTimeOffset? effectiveFrom = null)
    {
        var revision = GetRevision(revisionId);
        if (revision.Items.Count == 0)
        {
            throw new DomainException($"Revision {revision.RevisionCode} has no items.");
        }
        RevisionRules.Release(_revisions, revision, approver, now, comment, viaChangeOrder, effectiveFrom);
    }

    public string Describe() => $"{Usage} BOM {Name} (alt {Alternative})";
}

public class BomRevision : ControlledRevision
{
    private readonly List<BomItem> _items = [];

    private BomRevision() { }

    internal BomRevision(Guid bomId, string revisionCode, string? changeDescription, DateTimeOffset? effectiveFrom)
    {
        BomId = bomId;
        InitRevision(revisionCode, changeDescription, effectiveFrom);
    }

    public Guid BomId { get; private set; }
    public Guid? SourceRevisionId { get; internal set; }
    public IReadOnlyCollection<BomItem> Items => _items;

    public BomItem GetItem(Guid itemId)
    {
        return _items.FirstOrDefault(bomItem => bomItem.Id == itemId)
            ?? throw new DomainException("Item not found on this revision.");
    }

    public BomItem AddItem(BomItemData data)
    {
        EnsureEditable();
        var number = data.ItemNumber ?? (_items.Count == 0 ? 10 : _items.Max(bomItem => bomItem.ItemNumber) + 10);
        if (_items.Any(bomItem => bomItem.ItemNumber == number))
        {
            throw new DomainException($"Item number {number} is already used on revision {RevisionCode}.");
        }
        var item = new BomItem(Id, number, data);
        _items.Add(item);
        return item;
    }

    public void UpdateItem(Guid itemId, BomItemData data)
    {
        EnsureEditable();
        var item = GetItem(itemId);
        if (data.ItemNumber is { } itemNumber
            && itemNumber != item.ItemNumber
            && _items.Any(bomItem => bomItem.ItemNumber == itemNumber))
        {
            throw new DomainException($"Item number {itemNumber} is already used on revision {RevisionCode}.");
        }
        item.Apply(data);
    }

    public void RemoveItem(Guid itemId)
    {
        EnsureEditable();
        _items.Remove(GetItem(itemId));
    }

    /// <summary>
    /// Moves every line to a temporary number range. Persist this before <see cref="Reorder"/> so that the unique
    /// (revision, item number) index never sees two lines with the same number while rows are updated one by one.
    /// </summary>
    public void BeginRenumbering()
    {
        EnsureEditable();
        foreach (var bomItem in _items)
        {
            bomItem.SetNumber(bomItem.ItemNumber % 1_000_000 + 1_000_000);
        }
    }

    /// <summary>Renumbers lines in the given order (drag-and-drop reordering): 10, 20, 30 …</summary>
    public void Reorder(IReadOnlyList<Guid> orderedItemIds)
    {
        EnsureEditable();
        if (orderedItemIds.Count != _items.Count
            || orderedItemIds.Distinct().Count() != _items.Count
            || orderedItemIds.Any(id => _items.All(bomItem => bomItem.Id != id)))
        {
            throw new DomainException("The new order must list every item of the revision exactly once.");
        }
        for (var position = 0; position < orderedItemIds.Count; position++)
        {
            GetItem(orderedItemIds[position]).SetNumber((position + 1) * 10);
        }
    }

    internal void CopyItemsFrom(BomRevision source)
    {
        foreach (var item in source.Items.OrderBy(bomItem => bomItem.ItemNumber))
        {
            var copy = new BomItem(Id, item.ItemNumber, item.ToData());
            foreach (var bomItemSubstitute in item.Substitutes)
            {
                copy.AddSubstitute(
                    bomItemSubstitute.MaterialId,
                    bomItemSubstitute.QuantityFactor,
                    bomItemSubstitute.Priority,
                    bomItemSubstitute.Reason,
                    bomItemSubstitute.ValidFrom,
                    bomItemSubstitute.ValidTo);
            }
            _items.Add(copy);
        }
    }
}

/// <summary>Editable values of a BOM line.</summary>
public sealed record BomItemData(
    int? ItemNumber,
    Guid MaterialId,
    decimal Quantity,
    Guid UomId,
    BomItemCategory Category = BomItemCategory.Stock,
    decimal ScrapPercent = 0,
    bool IsFixedQuantity = false,
    int? OperationNumber = null,
    string? AlternateGroup = null,
    int AlternatePriority = 1,
    decimal UsageProbabilityPercent = 100,
    string? ReferenceDesignators = null,
    string? VariantCondition = null,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidTo = null,
    bool IsCritical = false,
    bool IsBackflushed = false,
    string? Notes = null);

/// <summary>A component line of a BOM revision.</summary>
public class BomItem : Entity
{
    private readonly List<BomItemSubstitute> _substitutes = [];

    private BomItem() { }

    internal BomItem(Guid bomRevisionId, int itemNumber, BomItemData data)
    {
        BomRevisionId = bomRevisionId;
        SetNumber(itemNumber);
        Apply(data with { ItemNumber = itemNumber });
    }

    public Guid BomRevisionId { get; private set; }
    /// <summary>Position number, conventionally 10, 20, 30 …</summary>
    public int ItemNumber { get; private set; }
    public Guid MaterialId { get; private set; }
    /// <summary>Quantity per <see cref="Bom.BaseQuantity"/> of the parent.</summary>
    public decimal Quantity { get; private set; }
    public Guid UomId { get; private set; }
    public BomItemCategory Category { get; private set; }
    /// <summary>Component scrap in percent: extra quantity issued to cover losses of this component.</summary>
    public decimal ScrapPercent { get; private set; }
    /// <summary>A fixed quantity per order (e.g. a setup gauge) that does not scale with the order quantity.</summary>
    public bool IsFixedQuantity { get; private set; }
    /// <summary>Component-to-operation mapping: the routing operation number at which the component is consumed.</summary>
    public int? OperationNumber { get; private set; }
    /// <summary>Lines with the same group are alternates for each other; priority 1 is the preferred choice.</summary>
    public string? AlternateGroup { get; private set; }
    public int AlternatePriority { get; private set; }
    /// <summary>Planned share of the requirement covered by this alternate (lines of a group should total 100).</summary>
    public decimal UsageProbabilityPercent { get; private set; }
    /// <summary>Placement positions, e.g. "R1,R2,C5" (electronics).</summary>
    public string? ReferenceDesignators { get; private set; }
    /// <summary>Configurable BOMs: option condition such as "Color=Red; Trim=Sport". The line applies when every
    /// key=value pair matches the variant's attributes. Null applies to every variant.</summary>
    public string? VariantCondition { get; private set; }
    public DateTimeOffset? ValidFrom { get; private set; }
    public DateTimeOffset? ValidTo { get; private set; }
    /// <summary>Critical (traceable) component: lot or serial must be recorded at consumption.</summary>
    public bool IsCritical { get; private set; }
    public bool IsBackflushed { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<BomItemSubstitute> Substitutes => _substitutes;

    internal void SetNumber(int number)
    {
        if (number <= 0)
        {
            throw new DomainException("Item number must be greater than zero.");
        }
        ItemNumber = number;
    }

    internal void Apply(BomItemData bomItemData)
    {
        if (bomItemData.ItemNumber is { } itemNumber)
        {
            SetNumber(itemNumber);
        }
        if (bomItemData.MaterialId == Guid.Empty)
        {
            throw new DomainException("Select a component material.");
        }
        MaterialId = bomItemData.MaterialId;
        Quantity = Guard.Positive(bomItemData.Quantity, "Quantity");
        UomId = bomItemData.UomId;
        Category = bomItemData.Category;
        if (bomItemData.ScrapPercent is < 0 or >= 100)
        {
            throw new DomainException("Scrap must be at least 0 and below 100 percent.");
        }
        ScrapPercent = bomItemData.ScrapPercent;
        IsFixedQuantity = bomItemData.IsFixedQuantity;
        if (bomItemData.OperationNumber is <= 0)
        {
            throw new DomainException("Operation number must be greater than zero.");
        }
        OperationNumber = bomItemData.OperationNumber;
        AlternateGroup = string.IsNullOrWhiteSpace(bomItemData.AlternateGroup)
            ? null
            : Guard.Code(bomItemData.AlternateGroup, "Alternate group");
        if (bomItemData.AlternatePriority is < 1 or > 99)
        {
            throw new DomainException("Alternate priority must be between 1 and 99.");
        }
        AlternatePriority = bomItemData.AlternatePriority;
        if (bomItemData.UsageProbabilityPercent is < 0 or > 100)
        {
            throw new DomainException("Usage probability must be between 0 and 100 percent.");
        }
        UsageProbabilityPercent = bomItemData.UsageProbabilityPercent;
        ReferenceDesignators = Guard.Optional(bomItemData.ReferenceDesignators, "Reference designators", 2000);
        VariantCondition = VariantConditions.Normalize(bomItemData.VariantCondition);
        if (bomItemData.ValidFrom is { } validFrom && bomItemData.ValidTo is { } validTo && validTo <= validFrom)
        {
            throw new DomainException("Valid to must be after valid from.");
        }
        ValidFrom = bomItemData.ValidFrom;
        ValidTo = bomItemData.ValidTo;
        IsCritical = bomItemData.IsCritical;
        IsBackflushed = bomItemData.IsBackflushed;
        Notes = Guard.Optional(bomItemData.Notes, "Notes", 1000);
    }

    public BomItemData ToData()
    {
        return new(
            ItemNumber,
            MaterialId,
            Quantity,
            UomId,
            Category,
            ScrapPercent,
            IsFixedQuantity,
            OperationNumber,
            AlternateGroup,
            AlternatePriority,
            UsageProbabilityPercent,
            ReferenceDesignators,
            VariantCondition,
            ValidFrom,
            ValidTo,
            IsCritical,
            IsBackflushed,
            Notes);
    }

    public bool IsValidAt(DateTimeOffset at)
    {
        return (ValidFrom is null || ValidFrom <= at) && (ValidTo is null || at < ValidTo);
    }

    /// <summary>The line is used in production (alternates with priority 1, or without a group).</summary>
    public bool IsPrimary => AlternateGroup is null || AlternatePriority == 1;

    public BomItemSubstitute AddSubstitute(
        Guid materialId,
        decimal quantityFactor,
        int priority,
        string? reason,
        DateTimeOffset? validFrom,
        DateTimeOffset? validTo)
    {
        if (materialId == MaterialId)
        {
            throw new DomainException("A component cannot substitute itself.");
        }
        if (_substitutes.Any(bomItemSubstitute => bomItemSubstitute.MaterialId == materialId))
        {
            throw new DomainException("This substitute is already defined for the line.");
        }
        var newSubstitute = new BomItemSubstitute(
            Id,
            materialId,
            quantityFactor,
            priority,
            reason,
            validFrom,
            validTo);
        _substitutes.Add(newSubstitute);
        return newSubstitute;
    }

    public void RemoveSubstitute(Guid substituteId)
    {
        _substitutes.Remove(_substitutes.FirstOrDefault(bomItemSubstitute => bomItemSubstitute.Id == substituteId)
            ?? throw new DomainException("Substitute not found on this line."));
    }
}

/// <summary>
/// A material that may replace the line's component (e.g. during a shortage). The substitute quantity is the line
/// quantity multiplied by <see cref="QuantityFactor"/>.
/// </summary>
public class BomItemSubstitute : Entity
{
    private BomItemSubstitute() { }

    internal BomItemSubstitute(
        Guid bomItemId,
        Guid materialId,
        decimal quantityFactor,
        int priority,
        string? reason,
        DateTimeOffset? validFrom,
        DateTimeOffset? validTo)
    {
        BomItemId = bomItemId;
        MaterialId = materialId;
        QuantityFactor = Guard.Positive(quantityFactor, "Quantity factor");
        Priority = priority is >= 1 and <= 99
            ? priority
            : throw new DomainException("Priority must be between 1 and 99.");
        Reason = Guard.Optional(reason, "Reason", 500);
        if (validFrom is { } validFromValue && validTo is { } validToValue && validToValue <= validFromValue)
        {
            throw new DomainException("Valid to must be after valid from.");
        }
        ValidFrom = validFrom;
        ValidTo = validTo;
    }

    public Guid BomItemId { get; private set; }
    public Guid MaterialId { get; private set; }
    public decimal QuantityFactor { get; private set; }
    public int Priority { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset? ValidFrom { get; private set; }
    public DateTimeOffset? ValidTo { get; private set; }

    public bool IsValidAt(DateTimeOffset at)
    {
        return (ValidFrom is null || ValidFrom <= at) && (ValidTo is null || at < ValidTo);
    }
}

/// <summary>Parses and evaluates "Key=Value; Key2=Value2" option conditions against variant attributes.</summary>
public static class VariantConditions
{
    public static IReadOnlyDictionary<string, string> Parse(string? text) => Parse(text, strict: true);

    private static Dictionary<string, string> Parse(string? text, bool strict)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text))
        {
            return result;
        }
        foreach (var part in text.Split(
            [';', ','],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var equipment = part.IndexOf('=');
            if (equipment <= 0 || equipment == part.Length - 1)
            {
                if (strict)
                {
                    throw new DomainException($"Condition '{part}' must have the form Key=Value.");
                }
                continue;
            }
            result[part[..equipment].Trim()] = part[(equipment + 1)..].Trim();
        }
        return result;
    }

    public static string? Normalize(string? text)
    {
        var parsed = Parse(text);
        if (parsed.Count == 0)
        {
            return null;
        }
        var normalized = string.Join("; ", parsed.Select(entry => $"{entry.Key}={entry.Value}"));
        return normalized.Length > 500
            ? throw new DomainException("Variant condition must be at most 500 characters.")
            : normalized;
    }

    /// <summary>True when the condition is empty, or every pair matches the attributes (case-insensitive).
    /// Without a variant (attributes null) only unconditional lines apply.</summary>
    public static bool Matches(string? condition, string? variantAttributes)
    {
        var required = Parse(condition);
        if (required.Count == 0)
        {
            return true;
        }
        if (variantAttributes is null)
        {
            return false;
        }
        var actual = Parse(variantAttributes, strict: false);
        return required.All(entry => actual.TryGetValue(entry.Key, out var actualValue)
            && string.Equals(actualValue, entry.Value, StringComparison.OrdinalIgnoreCase));
    }
}
