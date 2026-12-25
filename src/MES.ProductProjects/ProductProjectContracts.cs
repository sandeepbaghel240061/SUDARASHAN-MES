using MES.Domain.MasterData;

namespace MES.ProductProjects;

/// <summary>One component of the product: a material, how many are needed for one unit, and where it is used.</summary>
public sealed record ProjectComponentRequest(
    string MaterialCode,
    string MaterialName,
    decimal QuantityPerUnit,
    string UnitCode = "PC",
    int? OperationNumber = null,
    bool IsBackflushed = true);

/// <summary>One step of the routing of the product.</summary>
public sealed record ProjectOperationRequest(
    int OperationNumber,
    string Name,
    OperationType Type,
    decimal CycleTimeSeconds,
    decimal SetupTimeSeconds = 0,
    string? WorkInstructions = null);

/// <summary>
/// Everything needed to set up one product from end to end: the finished-good material (serialized or not), the
/// components, the approved BOM, the approved routing and, for serialized products, the serial number scheme.
/// </summary>
public sealed record ProductProjectRequest(
    string ProductCode,
    string ProductName,
    bool IsSerialized,
    IReadOnlyList<ProjectComponentRequest> Components,
    IReadOnlyList<ProjectOperationRequest> Operations,
    string UnitCode = "PC",
    string? SerialPattern = null,
    string? PlantCode = null,
    string? WorkCenterCode = null);

public sealed record ProductProjectDto(
    Guid ProductId,
    string ProductCode,
    string ProductName,
    Guid FinishedMaterialId,
    bool IsSerialized,
    Guid BomId,
    Guid RoutingId,
    Guid PlantId,
    string PlantCode,
    Guid? DefaultLineId,
    string? DefaultLineCode,
    string? SerialExample,
    IReadOnlyList<string> Steps);

public sealed record ProductProjectSummaryDto(
    Guid ProductId,
    string ProductCode,
    string ProductName,
    bool IsSerialized,
    bool HasReleasedBom,
    bool HasReleasedRouting,
    string? SerialExample);

public sealed record WalkthroughRequest(Guid ProductId, int Quantity, Guid? ProductionLineId = null);

/// <summary>What the walkthrough did: the order, the unit numbers and one line per step.</summary>
public sealed record WalkthroughResultDto(
    Guid OrderId,
    string OrderNumber,
    string FinalStatus,
    IReadOnlyList<string> SerialNumbers,
    IReadOnlyList<string> Steps);
