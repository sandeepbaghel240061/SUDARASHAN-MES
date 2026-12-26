using MES.Domain.Common;
using MES.Domain.MasterData;

namespace MES.Domain.Engineering;

public enum RoutingType
{
    /// <summary>The normal way to make the product.</summary>
    Standard = 1,
    /// <summary>Another approved way (other line, other machines); chosen when the standard one does not apply.</summary>
    Alternate = 2,
    /// <summary>Operations used to repair nonconforming units; never selected for normal production.</summary>
    Rework = 3,
}

/// <summary>
/// Routing header (aggregate root): the operation sequence to make a product. A routing can be defined for every
/// plant or narrowed to a plant, a production line or a work center, to a product variant and to a lot-size range.
/// These scope fields are the routing's selection conditions (conditional routing).
/// </summary>
public class Routing : TenantEntity
{
    private readonly List<RoutingRevision> _revisions = [];

    private Routing() { }

    public Routing(
        string code,
        Guid productId,
        RoutingType type,
        int alternative,
        string name,
        string? description,
        RoutingScope scope)
    {
        Code = Guard.Code(code, "Routing code");
        ProductId = productId;
        Type = type;
        Update(name, description, alternative, scope);
    }

    public string Code { get; private set; } = default!;
    public Guid ProductId { get; private set; }
    public RoutingType Type { get; private set; }
    /// <summary>Order of preference among routings of the same type and scope (1 = first choice).</summary>
    public int Alternative { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid? PlantId { get; private set; }
    public Guid? ProductionLineId { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    public Guid? ProductVariantId { get; private set; }
    public decimal? MinLotSize { get; private set; }
    public decimal? MaxLotSize { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<RoutingRevision> Revisions => _revisions;

    public RoutingScope Scope => new(PlantId, ProductionLineId, WorkCenterId, ProductVariantId, MinLotSize, MaxLotSize);

    public void Update(string name, string? description, int alternative, RoutingScope scope)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Alternative = alternative is >= 1 and <= 99
            ? alternative
            : throw new DomainException("Alternative must be between 1 and 99.");
        if (scope.ProductionLineId is not null && scope.PlantId is null)
        {
            throw new DomainException("Select the plant of the production line.");
        }
        if (scope.WorkCenterId is not null && scope.ProductionLineId is null)
        {
            throw new DomainException("Select the production line of the work center.");
        }
        if (scope.MinLotSize is < 0 || scope.MaxLotSize is <= 0)
        {
            throw new DomainException("Lot sizes must be positive.");
        }
        if (scope.MinLotSize is { } min && scope.MaxLotSize is { } max && max < min)
        {
            throw new DomainException("Maximum lot size must not be below the minimum.");
        }
        PlantId = scope.PlantId;
        ProductionLineId = scope.ProductionLineId;
        WorkCenterId = scope.WorkCenterId;
        ProductVariantId = scope.ProductVariantId;
        MinLotSize = scope.MinLotSize;
        MaxLotSize = scope.MaxLotSize;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    public RoutingRevision? EffectiveRevision(DateTimeOffset at) => RevisionRules.EffectiveAt(_revisions, at);

    public RoutingRevision GetRevision(Guid revisionId)
    {
        return _revisions.FirstOrDefault(routingRevision => routingRevision.Id == revisionId)
            ?? throw new DomainException("Revision not found on this routing.");
    }

    public RoutingRevision AddRevision(
        string revisionCode,
        string? changeDescription,
        DateTimeOffset? effectiveFrom,
        Guid? copyFromRevisionId)
    {
        RevisionRules.EnsureCanAdd(_revisions, revisionCode, $"Routing {Code}");
        var revision = new RoutingRevision(Id, revisionCode, changeDescription, effectiveFrom);
        if (copyFromRevisionId is { } sourceId)
        {
            revision.CopyFrom(GetRevision(sourceId));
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
        var errors = RoutingNetwork
            .Validate(revision)
            .Where(validationIssue => validationIssue.Severity == IssueSeverity.Error)
            .ToList();
        if (errors.Count > 0)
        {
            throw new DomainException($"Revision {revision.RevisionCode} cannot be released: {errors[0].Message}");
        }
        RevisionRules.Release(_revisions, revision, approver, now, comment, viaChangeOrder, effectiveFrom);
    }
}

public sealed record RoutingScope(
    Guid? PlantId = null,
    Guid? ProductionLineId = null,
    Guid? WorkCenterId = null,
    Guid? ProductVariantId = null,
    decimal? MinLotSize = null,
    decimal? MaxLotSize = null);

public class RoutingRevision : ControlledRevision
{
    private readonly List<RoutingOperation> _operations = [];
    private readonly List<OperationLink> _links = [];

    private RoutingRevision() { }

    internal RoutingRevision(
        Guid routingId,
        string revisionCode,
        string? changeDescription,
        DateTimeOffset? effectiveFrom)
    {
        RoutingId = routingId;
        InitRevision(revisionCode, changeDescription, effectiveFrom);
    }

    public Guid RoutingId { get; private set; }
    public Guid? SourceRevisionId { get; private set; }
    public IReadOnlyCollection<RoutingOperation> Operations => _operations;
    /// <summary>Explicit precedence. When empty, operations run strictly in operation-number order.</summary>
    public IReadOnlyCollection<OperationLink> Links => _links;

    public RoutingOperation GetOperation(Guid operationId)
    {
        return _operations.FirstOrDefault(routingOperation => routingOperation.Id == operationId)
            ?? throw new DomainException("Operation not found on this revision.");
    }

    public RoutingOperation AddOperation(RoutingOperationData data)
    {
        EnsureEditable();
        var number = data.OperationNumber
            ?? (_operations.Count == 0
                ? 10
                : _operations.Max(routingOperation => routingOperation.OperationNumber) + 10);
        if (_operations.Any(routingOperation => routingOperation.OperationNumber == number))
        {
            throw new DomainException($"Operation {number} already exists on revision {RevisionCode}.");
        }
        var operation = new RoutingOperation(Id, number, data);
        _operations.Add(operation);
        return operation;
    }

    public void UpdateOperation(Guid operationId, RoutingOperationData data)
    {
        EnsureEditable();
        var operation = GetOperation(operationId);
        if (data.OperationNumber is { } operationNumber && operationNumber != operation.OperationNumber)
        {
            if (_operations.Any(routingOperation => routingOperation.OperationNumber == operationNumber))
            {
                throw new DomainException($"Operation {operationNumber} already exists on revision {RevisionCode}.");
            }
            foreach (var operationLink in _links
                .Where(operationLink => operationLink.PredecessorNumber == operation.OperationNumber
                    || operationLink.SuccessorNumber == operation.OperationNumber)
                .ToList())
            {
                operationLink.Renumber(operation.OperationNumber, operationNumber);
            }
        }
        operation.Apply(data);
    }

    public void RemoveOperation(Guid operationId)
    {
        EnsureEditable();
        var operation = GetOperation(operationId);
        _links.RemoveAll(operationLink => operationLink.PredecessorNumber == operation.OperationNumber
            || operationLink.SuccessorNumber == operation.OperationNumber);
        _operations.Remove(operation);
    }

    public OperationLink AddLink(int predecessorNumber, int successorNumber)
    {
        EnsureEditable();
        if (predecessorNumber == successorNumber)
        {
            throw new DomainException("An operation cannot precede itself.");
        }
        if (_operations.All(routingOperation => routingOperation.OperationNumber != predecessorNumber)
            || _operations.All(routingOperation => routingOperation.OperationNumber != successorNumber))
        {
            throw new DomainException("Both operations must exist on the revision.");
        }
        if (_links.Any(operationLink => operationLink.PredecessorNumber == predecessorNumber
            && operationLink.SuccessorNumber == successorNumber))
        {
            throw new DomainException($"Operation {predecessorNumber} already precedes {successorNumber}.");
        }
        var link = new OperationLink(Id, predecessorNumber, successorNumber);
        _links.Add(link);
        if (RoutingNetwork.HasCycle(this))
        {
            _links.Remove(link);
            throw new DomainException(
                $"Linking {predecessorNumber} → {successorNumber} would create a loop in the operation sequence.");
        }
        return link;
    }

    public void RemoveLink(Guid linkId)
    {
        EnsureEditable();
        _links.Remove(_links.FirstOrDefault(operationLink => operationLink.Id == linkId)
            ?? throw new DomainException("Link not found."));
    }

    internal void CopyFrom(RoutingRevision source)
    {
        SourceRevisionId = source.Id;
        foreach (var operation in source.Operations.OrderBy(routingOperation => routingOperation.OperationNumber))
        {
            var copy = new RoutingOperation(Id, operation.OperationNumber, operation.ToData());
            foreach (var operationToolRequirement in operation.Tools)
            {
                copy.AddTool(
                    operationToolRequirement.ToolId,
                    operationToolRequirement.ToolType,
                    operationToolRequirement.Quantity,
                    operationToolRequirement.Notes);
            }
            foreach (var qualityCheckpoint in operation.Checkpoints.OrderBy(
                qualityCheckpoint => qualityCheckpoint.Sequence))
            {
                copy.AddCheckpoint(qualityCheckpoint.ToData());
            }
            _operations.Add(copy);
        }
        foreach (var operationLink in source.Links)
        {
            _links.Add(new OperationLink(Id, operationLink.PredecessorNumber, operationLink.SuccessorNumber));
        }
    }
}

/// <summary>Editable values of a routing operation.</summary>
public sealed record RoutingOperationData(
    int? OperationNumber,
    string Name,
    OperationType Type,
    Guid? OperationDefinitionId = null,
    string? Description = null,
    Guid? WorkCenterId = null,
    Guid? MachineId = null,
    Guid? ResourceId = null,
    decimal SetupTimeSeconds = 0,
    decimal CycleTimeSeconds = 60,
    decimal TeardownTimeSeconds = 0,
    decimal BaseQuantity = 1,
    decimal? TaktTimeSeconds = null,
    decimal LaborCount = 1,
    string? SkillCode = null,
    bool IsReportingPoint = true,
    string? WorkInstructions = null,
    string? DocumentCode = null);

public class RoutingOperation : Entity
{
    private readonly List<OperationToolRequirement> _tools = [];
    private readonly List<QualityCheckpoint> _checkpoints = [];

    private RoutingOperation() { }

    internal RoutingOperation(Guid routingRevisionId, int operationNumber, RoutingOperationData data)
    {
        RoutingRevisionId = routingRevisionId;
        Apply(data with { OperationNumber = operationNumber });
    }

    public Guid RoutingRevisionId { get; private set; }
    public int OperationNumber { get; private set; }
    /// <summary>The operation master this step was created from (optional).</summary>
    public Guid? OperationDefinitionId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public OperationType Type { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    public Guid? MachineId { get; private set; }
    public Guid? ResourceId { get; private set; }
    public decimal SetupTimeSeconds { get; private set; }
    /// <summary>Machine/labour time per <see cref="BaseQuantity"/> units.</summary>
    public decimal CycleTimeSeconds { get; private set; }
    public decimal TeardownTimeSeconds { get; private set; }
    public decimal BaseQuantity { get; private set; }
    /// <summary>Target takt for this station; compared with the cycle time per unit.</summary>
    public decimal? TaktTimeSeconds { get; private set; }
    /// <summary>Number of operators needed (fractions allowed for shared operators).</summary>
    public decimal LaborCount { get; private set; }
    /// <summary>Skill or qualification an operator needs (checked by the workforce module, Phase 7).</summary>
    public string? SkillCode { get; private set; }
    /// <summary>Production is confirmed at this operation (milestone).</summary>
    public bool IsReportingPoint { get; private set; }
    public string? WorkInstructions { get; private set; }
    /// <summary>Code of the controlled document (SOP, work instruction, drawing) that applies to this operation.</summary>
    public string? DocumentCode { get; private set; }

    public IReadOnlyCollection<OperationToolRequirement> Tools => _tools;
    public IReadOnlyCollection<QualityCheckpoint> Checkpoints => _checkpoints;

    public decimal CycleTimePerUnitSeconds => CycleTimeSeconds / BaseQuantity;

    /// <summary>Time to process a quantity: setup + teardown + quantity × cycle per unit.</summary>
    public decimal DurationSeconds(decimal quantity)
    {
        return SetupTimeSeconds + TeardownTimeSeconds + quantity * CycleTimePerUnitSeconds;
    }

    internal void Apply(RoutingOperationData routingOperationData)
    {
        if (routingOperationData.OperationNumber is { } operationNumber)
        {
            if (operationNumber is <= 0 or > 99999)
            {
                throw new DomainException("Operation number must be between 1 and 99999.");
            }
            OperationNumber = operationNumber;
        }
        Name = Guard.Required(routingOperationData.Name, "Operation name");
        Description = Guard.Optional(routingOperationData.Description, "Description", 2000);
        Type = routingOperationData.Type;
        OperationDefinitionId = routingOperationData.OperationDefinitionId;
        WorkCenterId = routingOperationData.WorkCenterId;
        MachineId = routingOperationData.MachineId;
        ResourceId = routingOperationData.ResourceId;
        SetupTimeSeconds = Guard.NonNegative(routingOperationData.SetupTimeSeconds, "Setup time");
        CycleTimeSeconds = Guard.Positive(routingOperationData.CycleTimeSeconds, "Cycle time");
        TeardownTimeSeconds = Guard.NonNegative(routingOperationData.TeardownTimeSeconds, "Teardown time");
        BaseQuantity = Guard.Positive(routingOperationData.BaseQuantity, "Base quantity");
        TaktTimeSeconds = routingOperationData.TaktTimeSeconds is null
            ? null
            : Guard.Positive(routingOperationData.TaktTimeSeconds.Value, "Takt time");
        LaborCount = Guard.NonNegative(routingOperationData.LaborCount, "Labor count");
        SkillCode = string.IsNullOrWhiteSpace(routingOperationData.SkillCode)
            ? null
            : Guard.Code(routingOperationData.SkillCode, "Skill code");
        IsReportingPoint = routingOperationData.IsReportingPoint;
        WorkInstructions = Guard.Optional(routingOperationData.WorkInstructions, "Work instructions", 4000);
        DocumentCode = string.IsNullOrWhiteSpace(routingOperationData.DocumentCode)
            ? null
            : Guard.Code(routingOperationData.DocumentCode, "Document code");
    }

    public RoutingOperationData ToData()
    {
        return new(
            OperationNumber,
            Name,
            Type,
            OperationDefinitionId,
            Description,
            WorkCenterId,
            MachineId,
            ResourceId,
            SetupTimeSeconds,
            CycleTimeSeconds,
            TeardownTimeSeconds,
            BaseQuantity,
            TaktTimeSeconds,
            LaborCount,
            SkillCode,
            IsReportingPoint,
            WorkInstructions,
            DocumentCode);
    }

    public OperationToolRequirement AddTool(Guid? toolId, string? toolType, decimal quantity, string? notes)
    {
        if (toolId is null && string.IsNullOrWhiteSpace(toolType))
        {
            throw new DomainException("Select a tool or enter a tool type.");
        }
        if (toolId is not null && _tools.Any(operationToolRequirement => operationToolRequirement.ToolId == toolId))
        {
            throw new DomainException("This tool is already required by the operation.");
        }
        var newToolRequirement = new OperationToolRequirement(Id, toolId, toolType, quantity, notes);
        _tools.Add(newToolRequirement);
        return newToolRequirement;
    }

    public void RemoveTool(Guid requirementId)
    {
        _tools.Remove(_tools.FirstOrDefault(operationToolRequirement => operationToolRequirement.Id == requirementId)
            ?? throw new DomainException("Tool requirement not found."));
    }

    public QualityCheckpoint AddCheckpoint(QualityCheckpointData data)
    {
        var sequence = data.Sequence
            ?? (_checkpoints.Count == 0 ? 10 : _checkpoints.Max(qualityCheckpoint => qualityCheckpoint.Sequence) + 10);
        if (_checkpoints.Any(qualityCheckpoint => qualityCheckpoint.Sequence == sequence))
        {
            throw new DomainException($"Checkpoint {sequence} already exists on the operation.");
        }
        var newCheckpoint = new QualityCheckpoint(Id, sequence, data);
        _checkpoints.Add(newCheckpoint);
        return newCheckpoint;
    }

    public void RemoveCheckpoint(Guid checkpointId)
    {
        _checkpoints.Remove(_checkpoints.FirstOrDefault(qualityCheckpoint => qualityCheckpoint.Id == checkpointId)
            ?? throw new DomainException("Checkpoint not found."));
    }
}

/// <summary>Precedence between two operations of the same revision (by operation number).</summary>
public class OperationLink : Entity
{
    private OperationLink() { }

    internal OperationLink(Guid routingRevisionId, int predecessorNumber, int successorNumber)
    {
        RoutingRevisionId = routingRevisionId;
        PredecessorNumber = predecessorNumber;
        SuccessorNumber = successorNumber;
    }

    public Guid RoutingRevisionId { get; private set; }
    public int PredecessorNumber { get; private set; }
    public int SuccessorNumber { get; private set; }

    internal void Renumber(int from, int to)
    {
        if (PredecessorNumber == from)
        {
            PredecessorNumber = to;
        }
        if (SuccessorNumber == from)
        {
            SuccessorNumber = to;
        }
    }
}

public class OperationToolRequirement : Entity
{
    private OperationToolRequirement() { }

    internal OperationToolRequirement(
        Guid routingOperationId,
        Guid? toolId,
        string? toolType,
        decimal quantity,
        string? notes)
    {
        RoutingOperationId = routingOperationId;
        ToolId = toolId;
        ToolType = Guard.Optional(toolType, "Tool type", 100);
        Quantity = Guard.Positive(quantity, "Quantity");
        Notes = Guard.Optional(notes, "Notes", 500);
    }

    public Guid RoutingOperationId { get; private set; }
    public Guid? ToolId { get; private set; }
    public string? ToolType { get; private set; }
    public decimal Quantity { get; private set; }
    public string? Notes { get; private set; }
}

public enum CheckpointType
{
    /// <summary>A measured value checked against limits.</summary>
    Variable = 1,
    /// <summary>Pass / fail.</summary>
    Attribute = 2,
    Visual = 3,
}

public sealed record QualityCheckpointData(
    int? Sequence,
    string Characteristic,
    CheckpointType Type,
    decimal? NominalValue = null,
    decimal? LowerLimit = null,
    decimal? UpperLimit = null,
    Guid? UomId = null,
    string? SamplingRule = null,
    bool IsMandatory = true,
    bool BlocksCompletion = true,
    string? Instructions = null);

/// <summary>
/// An inspection the operator or a gauge must record at the operation. Definitions are maintained here; recording
/// results is part of quality management (Phase 7).
/// </summary>
public class QualityCheckpoint : Entity
{
    private QualityCheckpoint() { }

    internal QualityCheckpoint(Guid routingOperationId, int sequence, QualityCheckpointData qualityCheckpointData)
    {
        RoutingOperationId = routingOperationId;
        Sequence = sequence > 0 ? sequence : throw new DomainException("Sequence must be greater than zero.");
        Characteristic = Guard.Required(qualityCheckpointData.Characteristic, "Characteristic");
        Type = qualityCheckpointData.Type;
        if (qualityCheckpointData.Type == CheckpointType.Variable)
        {
            if (qualityCheckpointData.LowerLimit is null && qualityCheckpointData.UpperLimit is null)
            {
                throw new DomainException("A measured checkpoint needs a lower or an upper limit.");
            }
            if (qualityCheckpointData.LowerLimit is { } lowerLimit
                && qualityCheckpointData.UpperLimit is { } upperLimit
                && upperLimit < lowerLimit)
            {
                throw new DomainException("Upper limit must not be below the lower limit.");
            }
            if (qualityCheckpointData.NominalValue is { } nominal
                && ((qualityCheckpointData.LowerLimit is { } lowerLimitValue && nominal < lowerLimitValue)
                    || (qualityCheckpointData.UpperLimit is { } upperLimitValue && nominal > upperLimitValue)))
            {
                throw new DomainException("The nominal value must lie within the limits.");
            }
        }
        NominalValue = qualityCheckpointData.NominalValue;
        LowerLimit = qualityCheckpointData.LowerLimit;
        UpperLimit = qualityCheckpointData.UpperLimit;
        UomId = qualityCheckpointData.UomId;
        SamplingRule = Guard.Optional(qualityCheckpointData.SamplingRule, "Sampling rule", 200);
        IsMandatory = qualityCheckpointData.IsMandatory;
        BlocksCompletion = qualityCheckpointData.BlocksCompletion;
        Instructions = Guard.Optional(qualityCheckpointData.Instructions, "Instructions", 1000);
    }

    public Guid RoutingOperationId { get; private set; }
    public int Sequence { get; private set; }
    public string Characteristic { get; private set; } = default!;
    public CheckpointType Type { get; private set; }
    public decimal? NominalValue { get; private set; }
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }
    public Guid? UomId { get; private set; }
    /// <summary>e.g. "Every unit", "1 in 10", "First and last piece".</summary>
    public string? SamplingRule { get; private set; }
    public bool IsMandatory { get; private set; }
    /// <summary>The operation cannot be completed until this checkpoint passes.</summary>
    public bool BlocksCompletion { get; private set; }
    public string? Instructions { get; private set; }

    public bool IsWithinLimits(decimal value)
    {
        return (LowerLimit is null || value >= LowerLimit) && (UpperLimit is null || value <= UpperLimit);
    }

    public QualityCheckpointData ToData()
    {
        return new(
            Sequence,
            Characteristic,
            Type,
            NominalValue,
            LowerLimit,
            UpperLimit,
            UomId,
            SamplingRule,
            IsMandatory,
            BlocksCompletion,
            Instructions);
    }
}
