using MES.Domain.Recipes;

namespace MES.Recipes;

public sealed record CreateRecipeRequest(string Code, string Revision, string Name, string ProductMaterialCode, decimal BatchSize, string? UomCode);
public sealed record AddRecipePhaseRequest(string Name, string? Instruction);
public sealed record AddRecipeIngredientRequest(string MaterialCode, decimal QuantityPerBatch, decimal TolerancePercent);
public sealed record AddRecipeParameterRequest(int PhaseSequence, string Name, string? Unit, decimal? Target, decimal? Minimum, decimal? Maximum, bool IsCritical);
public sealed record NewRevisionRequest(string Revision);
public sealed record RecipeFilter(RecipeStatus? Status, string? ProductMaterialCode);

public sealed record RecipeParameterDto(Guid Id, string Name, string? Unit, decimal? Target, decimal? Minimum, decimal? Maximum, bool IsCritical);
public sealed record RecipePhaseDto(Guid Id, int Sequence, string Name, string? Instruction, IReadOnlyList<RecipeParameterDto> Parameters);
public sealed record RecipeIngredientDto(Guid Id, string MaterialCode, decimal QuantityPerBatch, decimal TolerancePercent);

public sealed record RecipeDto(
    Guid Id,
    string Code,
    string Revision,
    string Name,
    string ProductMaterialCode,
    decimal BatchSize,
    string UomCode,
    RecipeStatus Status,
    DateTimeOffset? ReleasedAtUtc,
    string? ReleasedBy,
    IReadOnlyList<RecipePhaseDto> Phases,
    IReadOnlyList<RecipeIngredientDto> Ingredients);

public sealed record CreateBatchRequest(Guid RecipeId, decimal PlannedQuantity, string? ProductionOrderNumber);
public sealed record WeighIngredientRequest(decimal ActualQuantity, string LotNumber, string? DeviationNote);
public sealed record RecordBatchValueRequest(string Parameter, decimal Value, string? DeviationNote);
public sealed record CompleteBatchRequest(decimal ActualQuantity, string? ProductLotNumber, string? SignaturePassword = null, string? SignatureComment = null);
public sealed record AbortBatchRequest(string Reason);
public sealed record BatchFilter(BatchStatus? Status, string? RecipeCode);

public sealed record BatchValueDto(
    string Name, string? Unit, decimal? Target, decimal? Minimum, decimal? Maximum, bool IsCritical,
    decimal? ActualValue, bool? InSpecification, string? DeviationNote, string? RecordedBy, DateTimeOffset? RecordedAtUtc);

public sealed record BatchPhaseDto(
    int Sequence, string Name, string? Instruction, BatchPhaseStatus Status, DateTimeOffset? StartedAtUtc, string? StartedBy,
    DateTimeOffset? CompletedAtUtc, string? CompletedBy, IReadOnlyList<BatchValueDto> Values);

public sealed record BatchIngredientDto(
    Guid Id, string MaterialCode, decimal PlannedQuantity, decimal LowerLimit, decimal UpperLimit,
    decimal? ActualQuantity, string? LotNumber, string? DeviationNote);

public sealed record BatchDto(
    Guid Id,
    string Number,
    string RecipeCode,
    string RecipeRevision,
    string ProductMaterialCode,
    BatchStatus Status,
    decimal PlannedQuantity,
    decimal? ActualQuantity,
    string UomCode,
    string? ProductionOrderNumber,
    string? ProductLotNumber,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    int DeviationCount,
    string? AbortReason,
    IReadOnlyList<BatchPhaseDto> Phases,
    IReadOnlyList<BatchIngredientDto> Ingredients);
