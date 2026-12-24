using MES.Domain.Common;

namespace MES.Domain.Recipes;

public enum RecipeStatus
{
    Draft = 1,
    Released = 2,
    Obsolete = 3,
}

/// <summary>
/// A master recipe for batch and process manufacturing: the product, the nominal batch size, the ingredients
/// per batch and the phases in order, each with process parameters (target, limits, critical or not).
/// A released recipe is frozen; changes go into a new revision.
/// </summary>
public class Recipe : TenantEntity
{
    private readonly List<RecipePhase> phases = [];
    private readonly List<RecipeIngredient> ingredients = [];

    private Recipe() { }

    public Recipe(string code, string revision, string name, Guid productMaterialId, string productMaterialCode, decimal batchSize, string uomCode)
    {
        Code = Guard.Code(code, "Recipe code");
        Revision = Guard.Code(revision, "Revision");
        Name = Guard.Required(name, "Name", 200);
        ProductMaterialId = productMaterialId;
        ProductMaterialCode = productMaterialCode;
        if (batchSize <= 0 || batchSize > 100_000_000)
        {
            throw new DomainException("The batch size must be more than 0.");
        }
        BatchSize = batchSize;
        UomCode = Guard.Required(uomCode, "Unit", 20);
        Status = RecipeStatus.Draft;
    }

    public string Code { get; private set; } = default!;
    public string Revision { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public Guid ProductMaterialId { get; private set; }
    public string ProductMaterialCode { get; private set; } = default!;

    /// <summary>The nominal quantity one batch of this recipe makes.</summary>
    public decimal BatchSize { get; private set; }
    public string UomCode { get; private set; } = default!;
    public RecipeStatus Status { get; private set; }
    public DateTimeOffset? ReleasedAtUtc { get; private set; }
    public string? ReleasedBy { get; private set; }

    public IReadOnlyList<RecipePhase> Phases => phases;
    public IReadOnlyList<RecipeIngredient> Ingredients => ingredients;

    public RecipePhase AddPhase(string name, string? instruction)
    {
        RequireDraft();
        var phase = new RecipePhase(Id, phases.Count == 0 ? 1 : phases.Max(existing => existing.Sequence) + 1, name, instruction);
        phases.Add(phase);
        return phase;
    }

    public RecipeIngredient AddIngredient(Guid materialId, string materialCode, decimal quantityPerBatch, decimal tolerancePercent)
    {
        RequireDraft();
        if (ingredients.Any(existing => existing.MaterialId == materialId))
        {
            throw new DomainException($"{materialCode} is already an ingredient of this recipe.");
        }
        var ingredient = new RecipeIngredient(Id, materialId, materialCode, quantityPerBatch, tolerancePercent);
        ingredients.Add(ingredient);
        return ingredient;
    }

    public RecipeParameter AddParameter(int phaseSequence, string name, string? unit, decimal? target, decimal? minimum, decimal? maximum, bool isCritical)
    {
        RequireDraft();
        var phase = phases.FirstOrDefault(existing => existing.Sequence == phaseSequence)
            ?? throw new DomainException($"The recipe has no phase {phaseSequence}.");
        return phase.AddParameter(name, unit, target, minimum, maximum, isCritical);
    }

    public void Release(DateTimeOffset now, string releasedBy)
    {
        RequireDraft();
        if (phases.Count == 0)
        {
            throw new DomainException("A recipe needs at least one phase before it can be released.");
        }
        if (ingredients.Count == 0)
        {
            throw new DomainException("A recipe needs at least one ingredient before it can be released.");
        }
        Status = RecipeStatus.Released;
        ReleasedAtUtc = now;
        ReleasedBy = releasedBy;
    }

    public void MakeObsolete()
    {
        if (Status != RecipeStatus.Released)
        {
            throw new DomainException("Only a released recipe can be made obsolete.");
        }
        Status = RecipeStatus.Obsolete;
    }

    private void RequireDraft()
    {
        if (Status != RecipeStatus.Draft)
        {
            throw new DomainException($"Recipe {Code} revision {Revision} is {Status}; create a new revision to change it.");
        }
    }
}

public class RecipePhase : AuditableEntity
{
    private readonly List<RecipeParameter> parameters = [];

    private RecipePhase() { }

    internal RecipePhase(Guid recipeId, int sequence, string name, string? instruction)
    {
        RecipeId = recipeId;
        Sequence = sequence;
        Name = Guard.Required(name, "Phase name", 200);
        Instruction = Guard.Optional(instruction, "Instruction", 1000);
    }

    public Guid RecipeId { get; private set; }
    public int Sequence { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Instruction { get; private set; }
    public IReadOnlyList<RecipeParameter> Parameters => parameters;

    internal RecipeParameter AddParameter(string name, string? unit, decimal? target, decimal? minimum, decimal? maximum, bool isCritical)
    {
        if (parameters.Any(existing => string.Equals(existing.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"Phase {Sequence} already has a parameter {name}.");
        }
        var parameter = new RecipeParameter(Id, name!, unit, target, minimum, maximum, isCritical);
        parameters.Add(parameter);
        return parameter;
    }
}

public class RecipeParameter : AuditableEntity
{
    private RecipeParameter() { }

    internal RecipeParameter(Guid phaseId, string name, string? unit, decimal? target, decimal? minimum, decimal? maximum, bool isCritical)
    {
        PhaseId = phaseId;
        Name = Guard.Required(name, "Parameter name", 100);
        Unit = Guard.Optional(unit, "Unit", 20);
        if (minimum is not null && maximum is not null && minimum > maximum)
        {
            throw new DomainException("The minimum must not be above the maximum.");
        }
        if (target is not null && ((minimum is not null && target < minimum) || (maximum is not null && target > maximum)))
        {
            throw new DomainException("The target must lie between the minimum and the maximum.");
        }
        Target = target;
        Minimum = minimum;
        Maximum = maximum;
        IsCritical = isCritical;
    }

    public Guid PhaseId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Unit { get; private set; }
    public decimal? Target { get; private set; }
    public decimal? Minimum { get; private set; }
    public decimal? Maximum { get; private set; }

    /// <summary>A critical parameter must be recorded before its phase can be completed.</summary>
    public bool IsCritical { get; private set; }

    public bool IsInSpecification(decimal value) =>
        (Minimum is null || value >= Minimum) && (Maximum is null || value <= Maximum);
}

public class RecipeIngredient : AuditableEntity
{
    private RecipeIngredient() { }

    internal RecipeIngredient(Guid recipeId, Guid materialId, string materialCode, decimal quantityPerBatch, decimal tolerancePercent)
    {
        RecipeId = recipeId;
        MaterialId = materialId;
        MaterialCode = materialCode;
        if (quantityPerBatch <= 0)
        {
            throw new DomainException("The ingredient quantity must be more than 0.");
        }
        if (tolerancePercent is < 0 or > 100)
        {
            throw new DomainException("The tolerance must be between 0 and 100 percent.");
        }
        QuantityPerBatch = quantityPerBatch;
        TolerancePercent = tolerancePercent;
    }

    public Guid RecipeId { get; private set; }
    public Guid MaterialId { get; private set; }
    public string MaterialCode { get; private set; } = default!;
    public decimal QuantityPerBatch { get; private set; }
    public decimal TolerancePercent { get; private set; }
}
