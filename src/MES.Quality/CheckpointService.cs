using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.Production;
using MES.Domain.Quality;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface ICheckpointService
{
    /// <summary>The routing quality checkpoints of an order operation with their latest results.</summary>
    Task<OperationCheckpointsDto> ForOperationAsync(Guid orderOperationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a checkpoint result on an order operation (measured value or pass / fail). A failed result of a
    /// mandatory checkpoint opens a nonconformance unless one is already open for the same checkpoint and operation.
    /// </summary>
    Task<OperationCheckpointsDto> RecordAsync(
        Guid orderOperationId,
        CheckpointResultRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>A checkpoint with its latest result on one order operation.</summary>
internal sealed record CheckpointEvaluation(QualityCheckpoint Checkpoint, int RecordedCount, QualityMeasurement? Latest)
{
    public CheckpointState State
    {
        get
        {
            if (Latest is null)
            {
                return CheckpointState.Missing;
            }
            if (Latest.IsConforming)
            {
                return CheckpointState.Passed;
            }
            return CheckpointState.Failed;
        }
    }
}

/// <summary>In-process quality checkpoints defined on routing operations and recorded on order operations.</summary>
internal sealed class CheckpointService(
    QualityData data,
    IAccessGuard guard) : ICheckpointService, IOperationQualityGate
{
    private IApplicationDbContext Db => data.Db;

    public async Task<OperationCheckpointsDto> ForOperationAsync(
        Guid orderOperationId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var (order, operation) = await LoadOperationAsync(orderOperationId, tracking: false, cancellationToken);
        return await ToDtoAsync(order, operation, cancellationToken);
    }

    public async Task<OperationCheckpointsDto> RecordAsync(
        Guid orderOperationId,
        CheckpointResultRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Inspect, cancellationToken);
        await data.EnsureDefectCodeAsync(request.DefectCodeId, cancellationToken);
        var (order, operation) = await LoadOperationAsync(orderOperationId, tracking: false, cancellationToken);
        if (order.Status is OrderStatus.Created or OrderStatus.Closed or OrderStatus.Cancelled)
        {
            throw new ValidationFailedException("orderOperationId", $"Order {order.Number} is {order.Status}; no results can be recorded.");
        }
        if (operation.Status is OperationStatus.Completed or OperationStatus.Skipped)
        {
            throw new ValidationFailedException(
                "orderOperationId",
                $"Operation {operation.OperationNumber} is {operation.Status}; record results while it is open.");
        }
        var checkpoints = await CheckpointsOfAsync(operation, cancellationToken);
        var checkpoint = checkpoints.FirstOrDefault(existing => existing.Id == request.CheckpointId)
            ?? throw new ValidationFailedException("checkpointId", "The checkpoint does not belong to this operation.");
        if (checkpoint.Type == CheckpointType.Variable)
        {
            if (request.Value is null)
            {
                throw new ValidationFailedException("value", $"{checkpoint.Characteristic} is measured; enter the value.");
            }
        }
        else if (request.Passed is null)
        {
            throw new ValidationFailedException("passed", $"{checkpoint.Characteristic} is pass / fail; choose the result.");
        }

        var previousCount = await Db.QualityMeasurements.CountAsync(
            measurement => measurement.OrderOperationId == operation.Id && measurement.QualityCheckpointId == checkpoint.Id,
            cancellationToken);
        var materialId = await Db.Products
            .AsNoTracking()
            .Where(product => product.Id == order.ProductId)
            .Select(product => product.MaterialId)
            .FirstOrDefaultAsync(cancellationToken);
        var now = data.Now;
        var context = new MeasurementContext(
            MeasurementSource.OperationCheckpoint,
            materialId,
            order.PlantId,
            null,
            null,
            null,
            order.Id,
            operation.Id,
            checkpoint.Id,
            operation.AssignedMachineId ?? operation.MachineId,
            checkpoint.Characteristic,
            checkpoint.Type == CheckpointType.Variable ? checkpoint.LowerLimit : null,
            checkpoint.Type == CheckpointType.Variable ? checkpoint.UpperLimit : null);
        var measurement = new QualityMeasurement(
            context,
            previousCount + 1,
            checkpoint.Type == CheckpointType.Variable ? request.Value : null,
            checkpoint.Type == CheckpointType.Variable ? null : request.Passed,
            request.SerialNumber,
            request.DefectCodeId,
            request.Comment,
            now,
            guard.ActorName);
        Db.QualityMeasurements.Add(measurement);

        if (!measurement.IsConforming && checkpoint.IsMandatory)
        {
            await OpenNonconformanceIfNoneAsync(order, operation, checkpoint, measurement, materialId, cancellationToken);
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(order, operation, cancellationToken);
    }

    /// <summary>
    /// Refuses to finish an operation while a mandatory, blocking checkpoint has no result or its latest result
    /// failed. Called by production execution before an operation is completed.
    /// </summary>
    public async Task EnsureOperationCanFinishAsync(
        ProductionOrder order,
        OrderOperation operation,
        CancellationToken cancellationToken = default)
    {
        var evaluations = await EvaluateAsync(operation, cancellationToken);
        var blockingReasons = BlockingReasons(evaluations);
        if (blockingReasons.Count > 0)
        {
            throw new DomainException(
                $"Operation {operation.OperationNumber} cannot be finished: {string.Join("; ", blockingReasons)}.");
        }
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task OpenNonconformanceIfNoneAsync(
        ProductionOrder order,
        OrderOperation operation,
        QualityCheckpoint checkpoint,
        QualityMeasurement measurement,
        Guid? materialId,
        CancellationToken cancellationToken)
    {
        var alreadyOpen = await Db.Nonconformances.AnyAsync(
            nonconformance => nonconformance.OrderOperationId == operation.Id
                && nonconformance.QualityCheckpointId == checkpoint.Id
                && nonconformance.Status == NonconformanceStatus.Open,
            cancellationToken);
        if (alreadyOpen)
        {
            return;
        }
        var resultText = measurement.Value is { } value
            ? $"measured {value:0.######} (limits {checkpoint.LowerLimit?.ToString("0.######") ?? "–"} to {checkpoint.UpperLimit?.ToString("0.######") ?? "–"})"
            : "failed";
        var nonconformanceData = new NonconformanceData(
            $"{checkpoint.Characteristic} failed at operation {operation.OperationNumber} of {order.Number}",
            $"Checkpoint {checkpoint.Sequence} {resultText}." + (measurement.Comment is null ? "" : $" {measurement.Comment}"),
            NonconformanceSource.InProcess,
            DefectSeverity.Major,
            measurement.DefectCodeId,
            order.PlantId,
            materialId,
            null,
            null,
            order.Id,
            operation.Id,
            null,
            checkpoint.Id,
            null,
            null,
            null,
            null);
        var number = await data.NextNonconformanceNumberAsync(cancellationToken);
        Db.Nonconformances.Add(new Nonconformance(number, nonconformanceData, data.Now, guard.ActorName));
    }

    private static List<string> BlockingReasons(IReadOnlyList<CheckpointEvaluation> evaluations)
    {
        var reasons = new List<string>();
        foreach (var evaluation in evaluations)
        {
            var checkpoint = evaluation.Checkpoint;
            if (!checkpoint.IsMandatory || !checkpoint.BlocksCompletion)
            {
                continue;
            }
            if (evaluation.State == CheckpointState.Missing)
            {
                reasons.Add($"checkpoint {checkpoint.Sequence} {checkpoint.Characteristic} has no result");
            }
            else if (evaluation.State == CheckpointState.Failed)
            {
                reasons.Add($"checkpoint {checkpoint.Sequence} {checkpoint.Characteristic} failed");
            }
        }
        return reasons;
    }

    private async Task<List<CheckpointEvaluation>> EvaluateAsync(OrderOperation operation, CancellationToken cancellationToken)
    {
        var checkpoints = await CheckpointsOfAsync(operation, cancellationToken);
        if (checkpoints.Count == 0)
        {
            return [];
        }
        var checkpointIds = checkpoints.Select(checkpoint => checkpoint.Id).ToList();
        var measurements = await Db.QualityMeasurements
            .AsNoTracking()
            .Where(measurement => measurement.OrderOperationId == operation.Id
                && measurement.QualityCheckpointId != null
                && checkpointIds.Contains(measurement.QualityCheckpointId.Value)
                && measurement.IsValid)
            .ToListAsync(cancellationToken);
        var evaluations = new List<CheckpointEvaluation>();
        foreach (var checkpoint in checkpoints)
        {
            var ofCheckpoint = measurements
                .Where(measurement => measurement.QualityCheckpointId == checkpoint.Id)
                .OrderBy(measurement => measurement.RecordedAtUtc)
                .ThenBy(measurement => measurement.SampleNumber)
                .ToList();
            evaluations.Add(new CheckpointEvaluation(checkpoint, ofCheckpoint.Count, ofCheckpoint.LastOrDefault()));
        }
        return evaluations;
    }

    private async Task<List<QualityCheckpoint>> CheckpointsOfAsync(OrderOperation operation, CancellationToken cancellationToken)
    {
        if (operation.RoutingOperationId is not { } routingOperationId)
        {
            return [];
        }
        return await Db.Routings
            .AsNoTracking()
            .IgnoreQueryFilters()
            .SelectMany(routing => routing.Revisions)
            .SelectMany(revision => revision.Operations)
            .Where(routingOperation => routingOperation.Id == routingOperationId)
            .SelectMany(routingOperation => routingOperation.Checkpoints)
            .OrderBy(checkpoint => checkpoint.Sequence)
            .ToListAsync(cancellationToken);
    }

    private async Task<(ProductionOrder Order, OrderOperation Operation)> LoadOperationAsync(
        Guid orderOperationId,
        bool tracking,
        CancellationToken cancellationToken)
    {
        var orders = tracking ? Db.ProductionOrders : Db.ProductionOrders.AsNoTracking();
        var order = await orders
            .Include(existingOrder => existingOrder.Operations)
            .FirstOrDefaultAsync(
                existingOrder => existingOrder.Operations.Any(existingOperation => existingOperation.Id == orderOperationId),
                cancellationToken)
            ?? throw new NotFoundException("Operation", orderOperationId);
        return (order, order.GetOperation(orderOperationId));
    }

    private async Task<OperationCheckpointsDto> ToDtoAsync(
        ProductionOrder order,
        OrderOperation operation,
        CancellationToken cancellationToken)
    {
        var evaluations = await EvaluateAsync(operation, cancellationToken);
        var uomIds = evaluations
            .Where(evaluation => evaluation.Checkpoint.UomId is not null)
            .Select(evaluation => evaluation.Checkpoint.UomId!.Value)
            .Distinct()
            .ToList();
        var uomCodes = await data.UomCodesAsync(uomIds, cancellationToken);
        var checkpoints = new List<OperationCheckpointDto>();
        foreach (var evaluation in evaluations)
        {
            var checkpoint = evaluation.Checkpoint;
            checkpoints.Add(new OperationCheckpointDto(
                checkpoint.Id,
                checkpoint.Sequence,
                checkpoint.Characteristic,
                checkpoint.Type,
                checkpoint.NominalValue,
                checkpoint.LowerLimit,
                checkpoint.UpperLimit,
                checkpoint.UomId is { } uomId ? uomCodes.GetValueOrDefault(uomId) : null,
                checkpoint.SamplingRule,
                checkpoint.IsMandatory,
                checkpoint.BlocksCompletion,
                checkpoint.Instructions,
                evaluation.RecordedCount,
                evaluation.State,
                evaluation.Latest?.Value,
                evaluation.Latest?.RecordedAtUtc,
                evaluation.Latest?.RecordedBy));
        }
        var recentResults = await Db.QualityMeasurements
            .AsNoTracking()
            .Where(measurement => measurement.OrderOperationId == operation.Id)
            .OrderByDescending(measurement => measurement.RecordedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
        var recentResultRows = recentResults
            .Select(measurement => MeasurementReader.ToDto(new MeasurementRow(MeasurementReader.ToRecord(measurement), false)))
            .ToList();
        var blockingReasons = BlockingReasons(evaluations);
        return new OperationCheckpointsDto(
            operation.Id,
            order.Id,
            order.Number,
            operation.OperationNumber,
            operation.Name,
            blockingReasons.Count == 0,
            blockingReasons,
            checkpoints,
            recentResultRows);
    }
}
