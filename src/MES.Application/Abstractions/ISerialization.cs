using MES.Domain.Serialization;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Abstractions;

/// <summary>What the serial numbers are for.</summary>
public sealed record SerialAllocationRequest(
    Guid MaterialId,
    string MaterialCode,
    int Count,
    Guid? ProductionOrderId,
    string? OrderNumber,
    string? LineCode,
    string? PlantCode);

/// <summary>
/// Hands out unique serial numbers for a serial-controlled material. Without the serialization module the
/// default scheme ORDER-0001, ORDER-0002 ... is used.
/// </summary>
public interface ISerialNumberAllocator
{
    Task<IReadOnlyList<string>> AllocateAsync(SerialAllocationRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Says at which level defects are logged: against the order or against individual units.</summary>
public interface IDefectGranularityResolver
{
    Task<DefectGranularity> ResolveAsync(Guid? productId, Guid? productionLineId, Guid? plantId, CancellationToken cancellationToken = default);
}

internal sealed class NoDefectGranularityResolver : IDefectGranularityResolver
{
    public Task<DefectGranularity> ResolveAsync(Guid? productId, Guid? productionLineId, Guid? plantId, CancellationToken cancellationToken = default)
        => Task.FromResult(DefectGranularity.Unspecified);
}

public sealed class OrderPrefixSerialNumberAllocator(IApplicationDbContext db) : ISerialNumberAllocator
{
    public async Task<IReadOnlyList<string>> AllocateAsync(SerialAllocationRequest request, CancellationToken cancellationToken = default)
    {
        var alreadyProduced = request.ProductionOrderId is { } orderId
            ? await db.SerialUnits.CountAsync(serialUnit => serialUnit.ProducedByOrderId == orderId, cancellationToken)
            : 0;
        var prefix = request.OrderNumber ?? request.MaterialCode;
        var serialNumbers = new List<string>();
        for (var index = 1; index <= request.Count; index++)
        {
            serialNumbers.Add($"{prefix}-{alreadyProduced + index:0000}");
        }
        return serialNumbers;
    }
}

/// <summary>What a booking of good quantity is checked for.</summary>
public sealed record UnitBookingCheck(
    Guid ProductionOrderId,
    string OrderNumber,
    decimal OrderQuantity,
    decimal GoodAlreadyBooked,
    decimal GoodToBook,
    string? SerialNumber);

/// <summary>
/// A unit can only be booked (confirmed good) when it has no open defect. A unit with a defect of any type cannot
/// be booked until the defect is dispositioned: repaired, scrapped or accepted by concession. Without the rework
/// module nothing is checked.
/// </summary>
public interface IUnitBookingGate
{
    Task EnsureCanBookAsync(UnitBookingCheck check, CancellationToken cancellationToken = default);
}

internal sealed class NoUnitBookingGate : IUnitBookingGate
{
    public Task EnsureCanBookAsync(UnitBookingCheck check, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
