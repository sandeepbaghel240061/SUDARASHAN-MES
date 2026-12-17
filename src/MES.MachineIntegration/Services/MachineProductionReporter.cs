using MES.Domain.Common;
using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace MES.MachineIntegration.Services;

/// <summary>Result of reporting machine counts on the running operation.</summary>
internal sealed record MachineReportResult(bool Succeeded, string Message);

/// <summary>
/// Reports quantities counted by a machine on the production order operation running on that machine, using the
/// same domain rules as an operator report (the operation must be running, no over-reporting, order not on hold).
/// </summary>
internal sealed class MachineProductionReporter(MachineData data)
{
    private readonly Dictionary<Guid, ProductionOrder?> _orderByMachine = [];

    public async Task<(ProductionOrder Order, OrderOperation Operation)?> RunningOperationAsync(
        Guid machineId,
        CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(machineId, cancellationToken);
        if (order is null)
        {
            return null;
        }
        foreach (var operation in order.Operations)
        {
            if (operation.Status == OperationStatus.Running && operation.AssignedMachineId == machineId)
            {
                return (order, operation);
            }
        }
        return null;
    }

    public async Task<MachineReportResult> ReportAsync(
        Guid machineId,
        string machineCode,
        decimal goodQuantity,
        decimal scrapQuantity,
        string source,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var running = await RunningOperationAsync(machineId, cancellationToken);
        if (running is null)
        {
            return new MachineReportResult(
                false,
                $"{goodQuantity:0.###} good and {scrapQuantity:0.###} scrap counted, but no operation is running on the machine; not reported.");
        }
        var (order, operation) = running.Value;
        string? scrapReason = null;
        if (scrapQuantity > 0)
        {
            scrapReason = "Rejected by machine";
        }
        try
        {
            order.Confirm(
                operation.Id,
                new ConfirmationData(
                    goodQuantity,
                    scrapQuantity,
                    0,
                    scrapReason,
                    null,
                    machineId,
                    null,
                    false,
                    source),
                nowUtc,
                "machine:" + machineCode);
        }
        catch (DomainException exception)
        {
            return new MachineReportResult(
                false,
                $"Order {order.Number} operation {operation.OperationNumber}: {goodQuantity:0.###} good and {scrapQuantity:0.###} scrap not reported: {exception.Message}");
        }
        return new MachineReportResult(
            true,
            $"Order {order.Number} operation {operation.OperationNumber}: {goodQuantity:0.###} good and {scrapQuantity:0.###} scrap reported ({source}).");
    }

    private async Task<ProductionOrder?> LoadOrderAsync(Guid machineId, CancellationToken cancellationToken)
    {
        if (_orderByMachine.TryGetValue(machineId, out var cachedOrder))
        {
            return cachedOrder;
        }
        var order = await data.Db.ProductionOrders
            .Include(productionOrder => productionOrder.Operations)
            .Include(productionOrder => productionOrder.Components)
            .Include(productionOrder => productionOrder.Confirmations)
            .Include(productionOrder => productionOrder.Events)
            .AsSplitQuery()
            .Where(productionOrder => productionOrder.Operations.Any(orderOperation =>
                orderOperation.Status == OperationStatus.Running && orderOperation.AssignedMachineId == machineId))
            .OrderByDescending(productionOrder => productionOrder.Priority)
            .FirstOrDefaultAsync(cancellationToken);
        _orderByMachine[machineId] = order;
        return order;
    }
}
