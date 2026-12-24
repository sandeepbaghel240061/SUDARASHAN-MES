using MES.Domain.Common;

namespace MES.Domain.Rework;

/// <summary>The facts of a rework or repair order when it is reported.</summary>
public sealed record ReworkOrderData(
    string ProblemDescription,
    decimal Quantity,
    string? ReasonCode,
    Guid? ProductionOrderId,
    string? ProductionOrderNumber,
    Guid? MaterialId,
    string? MaterialCode,
    Guid? SerialUnitId,
    string? SerialNumber,
    Guid? MaterialLotId,
    string? LotNumber,
    int MaximumAttempts);

/// <summary>
/// A unit, serial number or quantity that was found defective and must be decided on: reworked, repaired,
/// accepted as it is, scrapped or sent back. Rework and repair run through numbered steps and end with a
/// re-inspection. A failed re-inspection starts the next attempt; when the allowed number of attempts is used up
/// the product can only be scrapped. The numbers of the order, material, lot and serial number are copied into
/// the row so that the history stays readable when master data changes.
/// </summary>
public class ReworkOrder : TenantEntity
{
    public const int DefaultMaximumAttempts = 3;
    public const int HardMaximumAttempts = 10;

    private readonly List<ReworkStep> steps = [];

    private ReworkOrder() { }

    public ReworkOrder(string number, ReworkOrderData data, string reportedBy, DateTimeOffset reportedAtUtc)
    {
        Number = Guard.Code(number, "Rework number");
        ProblemDescription = Guard.Required(data.ProblemDescription, "Problem description", 1000);
        if (data.Quantity <= 0 || data.Quantity > 1_000_000)
        {
            throw new DomainException("Quantity must be more than 0 and at most 1,000,000.");
        }
        if (data.SerialUnitId is not null && data.Quantity != 1)
        {
            throw new DomainException("A single serial number has the quantity 1.");
        }
        if (data.MaximumAttempts is < 1 or > HardMaximumAttempts)
        {
            throw new DomainException($"The number of attempts must be between 1 and {HardMaximumAttempts}.");
        }
        Quantity = data.Quantity;
        ReasonCode = string.IsNullOrWhiteSpace(data.ReasonCode) ? null : Guard.Code(data.ReasonCode, "Reason code");
        ProductionOrderId = data.ProductionOrderId;
        ProductionOrderNumber = data.ProductionOrderNumber;
        MaterialId = data.MaterialId;
        MaterialCode = data.MaterialCode;
        SerialUnitId = data.SerialUnitId;
        SerialNumber = data.SerialNumber;
        MaterialLotId = data.MaterialLotId;
        LotNumber = data.LotNumber;
        MaximumAttempts = data.MaximumAttempts;
        AttemptNumber = 1;
        Status = ReworkStatus.Open;
        ReportedBy = reportedBy;
        ReportedAtUtc = reportedAtUtc;
    }

    public string Number { get; private set; } = default!;
    public string ProblemDescription { get; private set; } = default!;
    public decimal Quantity { get; private set; }
    public string? ReasonCode { get; private set; }
    public Guid? ReasonCodeId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public string? ProductionOrderNumber { get; private set; }
    public Guid? MaterialId { get; private set; }
    public string? MaterialCode { get; private set; }
    public Guid? SerialUnitId { get; private set; }
    public string? SerialNumber { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public string? LotNumber { get; private set; }
    public ReworkStatus Status { get; private set; }
    public ReworkDisposition? Disposition { get; private set; }
    public string? DispositionNotes { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }

    /// <summary>The attempt that is running or waits for a decision; starts at 1.</summary>
    public int AttemptNumber { get; private set; }
    public int MaximumAttempts { get; private set; }
    public string ReportedBy { get; private set; } = default!;
    public DateTimeOffset ReportedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? ClosingNotes { get; private set; }

    public IReadOnlyList<ReworkStep> Steps => steps;

    public bool IsFinished => Status is ReworkStatus.Completed or ReworkStatus.Scrapped or ReworkStatus.Cancelled;

    /// <summary>Decides what is done. Rework and repair need at least one step; accepting as it is needs a justification.</summary>
    public void Decide(ReworkDisposition disposition, string? notes, IReadOnlyList<string> stepInstructions, string decidedBy, DateTimeOffset now)
    {
        if (Status != ReworkStatus.Open)
        {
            throw new DomainException($"Rework {Number} is {Status}; a decision is only possible while it is Open.");
        }
        DispositionNotes = Guard.Optional(notes, "Notes", 1000);
        if (disposition is ReworkDisposition.UseAsIs or ReworkDisposition.Scrap && string.IsNullOrWhiteSpace(DispositionNotes))
        {
            throw new DomainException(disposition == ReworkDisposition.UseAsIs
                ? "Accepting a product as it is needs a written justification."
                : "Scrapping needs a note that says why.");
        }
        Disposition = disposition;
        DecidedBy = decidedBy;
        DecidedAtUtc = now;

        switch (disposition)
        {
            case ReworkDisposition.Rework:
            case ReworkDisposition.Repair:
                var instructions = stepInstructions
                    .Where(instruction => !string.IsNullOrWhiteSpace(instruction))
                    .ToList();
                if (instructions.Count == 0)
                {
                    throw new DomainException("Rework and repair need at least one step.");
                }
                var nextSequence = steps.Count == 0 ? 1 : steps.Max(step => step.Sequence) + 1;
                foreach (var instruction in instructions)
                {
                    steps.Add(new ReworkStep(Id, AttemptNumber, nextSequence++, instruction));
                }
                Status = ReworkStatus.InProgress;
                break;
            case ReworkDisposition.Scrap:
                Close(ReworkStatus.Scrapped, notes, now);
                break;
            default:
                Close(ReworkStatus.Completed, notes, now);
                break;
        }
    }

    /// <summary>Marks one step of the running attempt as done. When the last step is done the order waits for re-inspection.</summary>
    public void CompleteStep(Guid stepId, string? resultNotes, string completedBy, DateTimeOffset now)
    {
        if (Status != ReworkStatus.InProgress)
        {
            throw new DomainException($"Rework {Number} is {Status}; steps can only be completed while it is InProgress.");
        }
        var step = steps.FirstOrDefault(existing => existing.Id == stepId && existing.AttemptNumber == AttemptNumber)
            ?? throw new DomainException("This step does not belong to the running attempt.");
        var earlierOpenStep = steps.Any(existing =>
            existing.AttemptNumber == AttemptNumber && existing.Sequence < step.Sequence && !existing.IsDone);
        if (earlierOpenStep)
        {
            throw new DomainException("Complete the steps in order; an earlier step is still open.");
        }
        step.Complete(resultNotes, completedBy, now);
        if (steps.Where(existing => existing.AttemptNumber == AttemptNumber).All(existing => existing.IsDone))
        {
            Status = ReworkStatus.AwaitingReinspection;
        }
    }

    /// <summary>
    /// Records the re-inspection. A pass finishes the order. A failure starts the next attempt (back to Open for a
    /// new decision) or, when all attempts are used, scraps the product.
    /// </summary>
    public void Reinspect(bool passed, string? notes, string inspectedBy, DateTimeOffset now)
    {
        if (Status != ReworkStatus.AwaitingReinspection)
        {
            throw new DomainException($"Rework {Number} is {Status}; it is not waiting for a re-inspection.");
        }
        if (passed)
        {
            Close(ReworkStatus.Completed, notes, now);
            return;
        }
        if (AttemptNumber >= MaximumAttempts)
        {
            Close(ReworkStatus.Scrapped, $"Failed the re-inspection of attempt {AttemptNumber}; no attempts left. {notes}".Trim(), now);
            return;
        }
        AttemptNumber++;
        Disposition = null;
        DecidedBy = null;
        DecidedAtUtc = null;
        DispositionNotes = Guard.Optional($"Attempt {AttemptNumber - 1} failed the re-inspection. {notes}".Trim(), "Notes", 1000);
        Status = ReworkStatus.Open;
    }

    public void Cancel(string reason, DateTimeOffset now)
    {
        if (IsFinished)
        {
            throw new DomainException($"Rework {Number} is already {Status}.");
        }
        Close(ReworkStatus.Cancelled, Guard.Required(reason, "Reason", 1000), now);
    }

    public void AttachReasonCode(Guid? reasonCodeId) => ReasonCodeId = reasonCodeId;

    private void Close(ReworkStatus finalStatus, string? notes, DateTimeOffset now)
    {
        Status = finalStatus;
        ClosedAtUtc = now;
        ClosingNotes = Guard.Optional(notes, "Notes", 1000);
    }
}

/// <summary>One instruction of a rework or repair attempt, done in sequence by an operator.</summary>
public class ReworkStep : AuditableEntity
{
    private ReworkStep() { }

    public ReworkStep(Guid reworkOrderId, int attemptNumber, int sequence, string instruction)
    {
        ReworkOrderId = reworkOrderId;
        AttemptNumber = attemptNumber;
        Sequence = sequence;
        Instruction = Guard.Required(instruction, "Instruction", 500);
    }

    public Guid ReworkOrderId { get; private set; }
    public int AttemptNumber { get; private set; }
    public int Sequence { get; private set; }
    public string Instruction { get; private set; } = default!;
    public bool IsDone => CompletedAtUtc is not null;
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? CompletedBy { get; private set; }
    public string? ResultNotes { get; private set; }

    internal void Complete(string? resultNotes, string completedBy, DateTimeOffset now)
    {
        if (IsDone)
        {
            throw new DomainException("The step is already done.");
        }
        ResultNotes = Guard.Optional(resultNotes, "Result notes", 500);
        CompletedBy = completedBy;
        CompletedAtUtc = now;
    }
}
