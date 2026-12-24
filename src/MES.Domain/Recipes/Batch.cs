using MES.Domain.Common;

namespace MES.Domain.Recipes;

public enum BatchStatus
{
    Created = 1,
    Running = 2,
    Completed = 3,
    Aborted = 4,
}

public enum BatchPhaseStatus
{
    Pending = 1,
    Running = 2,
    Completed = 3,
}

/// <summary>
/// The record of one batch made from a released recipe: planned quantity, ingredient weighing with lot numbers,
/// the phases done in order and the process values recorded in them. The phases and limits are copied from the
/// recipe when the batch is created, so the record stays complete when the recipe changes later. A value outside
/// its limits needs a deviation note and is counted as a deviation of the batch.
/// </summary>
public class Batch : TenantEntity
{
    private readonly List<BatchPhase> phases = [];
    private readonly List<BatchIngredient> ingredients = [];

    private Batch() { }

    public Batch(string number, Recipe recipe, decimal plannedQuantity, string? productionOrderNumber)
    {
        if (recipe.Status != RecipeStatus.Released)
        {
            throw new DomainException($"Recipe {recipe.Code} revision {recipe.Revision} is {recipe.Status}; only a released recipe can be used for a batch.");
        }
        if (plannedQuantity <= 0 || plannedQuantity > 100_000_000)
        {
            throw new DomainException("The planned quantity must be more than 0.");
        }
        Number = Guard.Code(number, "Batch number");
        RecipeId = recipe.Id;
        RecipeCode = recipe.Code;
        RecipeRevision = recipe.Revision;
        ProductMaterialCode = recipe.ProductMaterialCode;
        PlannedQuantity = plannedQuantity;
        UomCode = recipe.UomCode;
        ProductionOrderNumber = Guard.Optional(productionOrderNumber, "Order number", 50);
        Status = BatchStatus.Created;
        var scale = plannedQuantity / recipe.BatchSize;
        foreach (var phase in recipe.Phases.OrderBy(existing => existing.Sequence))
        {
            phases.Add(new BatchPhase(Id, phase));
        }
        foreach (var ingredient in recipe.Ingredients)
        {
            ingredients.Add(new BatchIngredient(Id, ingredient, Math.Round(ingredient.QuantityPerBatch * scale, 4)));
        }
    }

    public string Number { get; private set; } = default!;
    public Guid RecipeId { get; private set; }
    public string RecipeCode { get; private set; } = default!;
    public string RecipeRevision { get; private set; } = default!;
    public string ProductMaterialCode { get; private set; } = default!;
    public decimal PlannedQuantity { get; private set; }
    public decimal? ActualQuantity { get; private set; }
    public string UomCode { get; private set; } = default!;
    public string? ProductionOrderNumber { get; private set; }
    public string? ProductLotNumber { get; private set; }
    public BatchStatus Status { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }
    public int DeviationCount { get; private set; }
    public string? AbortReason { get; private set; }

    public IReadOnlyList<BatchPhase> Phases => phases;
    public IReadOnlyList<BatchIngredient> Ingredients => ingredients;

    public void Start(DateTimeOffset now)
    {
        if (Status != BatchStatus.Created)
        {
            throw new DomainException($"Batch {Number} is {Status}.");
        }
        Status = BatchStatus.Running;
        StartedAtUtc = now;
    }

    public void WeighIngredient(Guid ingredientId, decimal actualQuantity, string lotNumber, string? deviationNote)
    {
        RequireRunning();
        var ingredient = ingredients.FirstOrDefault(existing => existing.Id == ingredientId)
            ?? throw new DomainException("This ingredient does not belong to the batch.");
        if (ingredient.Record(actualQuantity, lotNumber, deviationNote))
        {
            DeviationCount++;
        }
    }

    public void StartPhase(int sequence, string actor, DateTimeOffset now)
    {
        RequireRunning();
        var phase = FindPhase(sequence);
        if (phases.Any(existing => existing.Status == BatchPhaseStatus.Running))
        {
            throw new DomainException("Finish the running phase first.");
        }
        if (phases.Any(existing => existing.Sequence < sequence && existing.Status != BatchPhaseStatus.Completed))
        {
            throw new DomainException($"Phase {sequence} cannot start before the earlier phases are completed.");
        }
        phase.Start(actor, now);
    }

    public void RecordValue(int sequence, string parameterName, decimal value, string? deviationNote, string actor, DateTimeOffset now)
    {
        RequireRunning();
        var phase = FindPhase(sequence);
        if (phase.Status != BatchPhaseStatus.Running)
        {
            throw new DomainException($"Phase {sequence} is not running; start it before recording values.");
        }
        if (phase.RecordValue(parameterName, value, deviationNote, actor, now))
        {
            DeviationCount++;
        }
    }

    public void CompletePhase(int sequence, string actor, DateTimeOffset now)
    {
        RequireRunning();
        FindPhase(sequence).Complete(actor, now);
    }

    public void Complete(decimal actualQuantity, string? productLotNumber, DateTimeOffset now)
    {
        RequireRunning();
        if (phases.Any(existing => existing.Status != BatchPhaseStatus.Completed))
        {
            throw new DomainException("All phases must be completed before the batch can be completed.");
        }
        var missing = ingredients.Where(existing => existing.ActualQuantity is null).Select(existing => existing.MaterialCode).ToList();
        if (missing.Count > 0)
        {
            throw new DomainException($"Weigh all ingredients first: {string.Join(", ", missing)}.");
        }
        if (actualQuantity < 0 || actualQuantity > 100_000_000)
        {
            throw new DomainException("The actual quantity is not valid.");
        }
        ActualQuantity = actualQuantity;
        ProductLotNumber = string.IsNullOrWhiteSpace(productLotNumber) ? null : Guard.Code(productLotNumber, "Lot number");
        Status = BatchStatus.Completed;
        FinishedAtUtc = now;
    }

    public void Abort(string reason, DateTimeOffset now)
    {
        if (Status is not (BatchStatus.Created or BatchStatus.Running))
        {
            throw new DomainException($"Batch {Number} is {Status}.");
        }
        AbortReason = Guard.Required(reason, "Reason", 500);
        Status = BatchStatus.Aborted;
        FinishedAtUtc = now;
    }

    private BatchPhase FindPhase(int sequence) =>
        phases.FirstOrDefault(existing => existing.Sequence == sequence) ?? throw new DomainException($"The batch has no phase {sequence}.");

    private void RequireRunning()
    {
        if (Status != BatchStatus.Running)
        {
            throw new DomainException($"Batch {Number} is {Status}; start it first.");
        }
    }
}

public class BatchPhase : AuditableEntity
{
    private readonly List<BatchValue> values = [];

    private BatchPhase() { }

    internal BatchPhase(Guid batchId, RecipePhase recipePhase)
    {
        BatchId = batchId;
        Sequence = recipePhase.Sequence;
        Name = recipePhase.Name;
        Instruction = recipePhase.Instruction;
        Status = BatchPhaseStatus.Pending;
        foreach (var parameter in recipePhase.Parameters)
        {
            values.Add(new BatchValue(Id, parameter));
        }
    }

    public Guid BatchId { get; private set; }
    public int Sequence { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Instruction { get; private set; }
    public BatchPhaseStatus Status { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public string? StartedBy { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? CompletedBy { get; private set; }
    public IReadOnlyList<BatchValue> Values => values;

    internal void Start(string actor, DateTimeOffset now)
    {
        if (Status != BatchPhaseStatus.Pending)
        {
            throw new DomainException($"Phase {Sequence} is {Status}.");
        }
        Status = BatchPhaseStatus.Running;
        StartedAtUtc = now;
        StartedBy = actor;
    }

    internal bool RecordValue(string parameterName, decimal value, string? deviationNote, string actor, DateTimeOffset now)
    {
        var entry = values.FirstOrDefault(existing => string.Equals(existing.Name, parameterName?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException($"Phase {Sequence} has no parameter {parameterName}.");
        return entry.Record(value, deviationNote, actor, now);
    }

    internal void Complete(string actor, DateTimeOffset now)
    {
        if (Status != BatchPhaseStatus.Running)
        {
            throw new DomainException($"Phase {Sequence} is {Status}; only a running phase can be completed.");
        }
        var missing = values.Where(existing => existing.IsCritical && existing.ActualValue is null).Select(existing => existing.Name).ToList();
        if (missing.Count > 0)
        {
            throw new DomainException($"Record the critical parameters first: {string.Join(", ", missing)}.");
        }
        Status = BatchPhaseStatus.Completed;
        CompletedAtUtc = now;
        CompletedBy = actor;
    }
}

public class BatchValue : AuditableEntity
{
    private BatchValue() { }

    internal BatchValue(Guid phaseId, RecipeParameter parameter)
    {
        PhaseId = phaseId;
        Name = parameter.Name;
        Unit = parameter.Unit;
        Target = parameter.Target;
        Minimum = parameter.Minimum;
        Maximum = parameter.Maximum;
        IsCritical = parameter.IsCritical;
    }

    public Guid PhaseId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Unit { get; private set; }
    public decimal? Target { get; private set; }
    public decimal? Minimum { get; private set; }
    public decimal? Maximum { get; private set; }
    public bool IsCritical { get; private set; }
    public decimal? ActualValue { get; private set; }
    public bool? InSpecification { get; private set; }
    public string? DeviationNote { get; private set; }
    public string? RecordedBy { get; private set; }
    public DateTimeOffset? RecordedAtUtc { get; private set; }

    /// <summary>Stores the value; returns true when it is a new deviation (outside the limits).</summary>
    internal bool Record(decimal value, string? deviationNote, string actor, DateTimeOffset now)
    {
        var inSpecification = (Minimum is null || value >= Minimum) && (Maximum is null || value <= Maximum);
        if (!inSpecification && string.IsNullOrWhiteSpace(deviationNote))
        {
            throw new DomainException($"{Name} = {value:0.####} is outside the limits ({Minimum:0.####} to {Maximum:0.####}); give a deviation note to record it.");
        }
        var wasDeviation = InSpecification == false;
        ActualValue = value;
        InSpecification = inSpecification;
        DeviationNote = inSpecification ? null : Guard.Required(deviationNote, "Deviation note", 500);
        RecordedBy = actor;
        RecordedAtUtc = now;
        return !inSpecification && !wasDeviation;
    }
}

public class BatchIngredient : AuditableEntity
{
    private BatchIngredient() { }

    internal BatchIngredient(Guid batchId, RecipeIngredient ingredient, decimal plannedQuantity)
    {
        BatchId = batchId;
        MaterialId = ingredient.MaterialId;
        MaterialCode = ingredient.MaterialCode;
        PlannedQuantity = plannedQuantity;
        TolerancePercent = ingredient.TolerancePercent;
    }

    public Guid BatchId { get; private set; }
    public Guid MaterialId { get; private set; }
    public string MaterialCode { get; private set; } = default!;
    public decimal PlannedQuantity { get; private set; }
    public decimal TolerancePercent { get; private set; }
    public decimal? ActualQuantity { get; private set; }
    public string? LotNumber { get; private set; }
    public string? DeviationNote { get; private set; }

    public decimal LowerLimit => PlannedQuantity * (1 - TolerancePercent / 100);
    public decimal UpperLimit => PlannedQuantity * (1 + TolerancePercent / 100);

    internal bool Record(decimal actualQuantity, string lotNumber, string? deviationNote)
    {
        if (actualQuantity < 0)
        {
            throw new DomainException("The weighed quantity cannot be negative.");
        }
        var inTolerance = actualQuantity >= LowerLimit && actualQuantity <= UpperLimit;
        if (!inTolerance && string.IsNullOrWhiteSpace(deviationNote))
        {
            throw new DomainException($"{MaterialCode}: {actualQuantity:0.####} is outside the tolerance ({LowerLimit:0.####} to {UpperLimit:0.####}); give a deviation note.");
        }
        var wasDeviation = DeviationNote is not null;
        ActualQuantity = actualQuantity;
        LotNumber = Guard.Code(lotNumber, "Lot number");
        DeviationNote = inTolerance ? null : Guard.Required(deviationNote, "Deviation note", 500);
        return !inTolerance && !wasDeviation;
    }
}
