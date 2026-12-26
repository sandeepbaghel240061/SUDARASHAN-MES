using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Dispensing;
using MES.Domain.Inventory;
using MES.Domain.Recipes;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Dispensing;

public interface IDispensingService
{
    Task<ScaleDto> CreateScaleAsync(CreateScaleRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScaleDto>> ListScalesAsync(CancellationToken cancellationToken = default);
    Task<ScaleDto> CalibrateScaleAsync(Guid scaleId, CancellationToken cancellationToken = default);
    Task<ScaleDto> DeactivateScaleAsync(Guid scaleId, CancellationToken cancellationToken = default);
    Task<ScaleDto> ConfigureScaleConnectionAsync(Guid scaleId, ScaleConnectionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reads the current weight from the scale through its network or serial connection.</summary>
    Task<ScaleReadingDto> ReadScaleAsync(Guid scaleId, CancellationToken cancellationToken = default);
    Task<DispensingWorklistDto> WorklistAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DispensingRecordDto>> RecordsAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<DispenseResultDto> DispenseAsync(Guid batchId, Guid batchIngredientId, DispenseRequest request, CancellationToken cancellationToken = default);
    Task<DispensingRecordDto> VerifyAsync(Guid recordId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Weighing and dispensing: ingredients of a running batch are weighed on calibrated scales, one container at a
/// time, against the tolerance of the recipe, with a lot check and a confirmation by a second person.
/// </summary>
internal sealed class DispensingService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock, IDispensedLotStock lotStock, IScaleReader scaleReader) : IDispensingService
{
    // ---- scales -----------------------------------------------------------------------------------

    public async Task<ScaleDto> CreateScaleAsync(CreateScaleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Manage, cancellationToken);
        var scale = new WeighingScale(
            request.Code, request.Name, request.UnitCode, request.Capacity, request.Resolution, request.CalibrationIntervalDays, request.Location);
        if (await db.WeighingScales.AnyAsync(existing => existing.Code == scale.Code, cancellationToken))
        {
            throw new ConflictException($"Scale {scale.Code} already exists.");
        }
        db.WeighingScales.Add(scale);
        audit.Record(AuditAction.BusinessEvent, nameof(WeighingScale), scale.Id.ToString(), $"Scale {scale.Code} created");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scale);
    }

    public async Task<IReadOnlyList<ScaleDto>> ListScalesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Read, cancellationToken);
        var scales = await db.WeighingScales.AsNoTracking().OrderBy(scale => scale.Code).ToListAsync(cancellationToken);
        return scales.Select(ToDto).ToList();
    }

    public async Task<ScaleDto> CalibrateScaleAsync(Guid scaleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Manage, cancellationToken);
        var scale = await LoadScaleAsync(scaleId, cancellationToken);
        scale.Calibrate(clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(WeighingScale), scale.Id.ToString(), $"Scale {scale.Code} calibrated");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scale);
    }

    public async Task<ScaleDto> ConfigureScaleConnectionAsync(Guid scaleId, ScaleConnectionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Manage, cancellationToken);
        var scale = await LoadScaleAsync(scaleId, cancellationToken);
        scale.ConfigureConnection(request.ConnectionType, request.Address, request.Port, request.BaudRate, request.Protocol);
        audit.Record(AuditAction.BusinessEvent, nameof(WeighingScale), scale.Id.ToString(), $"Scale {scale.Code}: connection set to {scale.ConnectionType}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scale);
    }

    public async Task<ScaleReadingDto> ReadScaleAsync(Guid scaleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Operate, cancellationToken);
        var scale = await LoadScaleAsync(scaleId, cancellationToken);
        return await scaleReader.ReadAsync(scale, cancellationToken);
    }

    public async Task<ScaleDto> DeactivateScaleAsync(Guid scaleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Manage, cancellationToken);
        var scale = await LoadScaleAsync(scaleId, cancellationToken);
        scale.Deactivate();
        audit.Record(AuditAction.BusinessEvent, nameof(WeighingScale), scale.Id.ToString(), $"Scale {scale.Code} switched off");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scale);
    }

    // ---- dispensing -------------------------------------------------------------------------------

    public async Task<DispensingWorklistDto> WorklistAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Read, cancellationToken);
        var batch = await LoadBatchAsync(batchId, cancellationToken);
        var records = await RecordsOfBatchAsync(batchId, cancellationToken);
        var lines = batch.Ingredients.Select(ingredient => ToLine(ingredient, records)).ToList();
        return new DispensingWorklistDto(batch.Id, batch.Number, batch.Status.ToString(), lines);
    }

    public async Task<IReadOnlyList<DispensingRecordDto>> RecordsAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Read, cancellationToken);
        var records = await RecordsOfBatchAsync(batchId, cancellationToken);
        return records.OrderBy(record => record.WeighedAtUtc).Select(ToDto).ToList();
    }

    public async Task<DispenseResultDto> DispenseAsync(Guid batchId, Guid batchIngredientId, DispenseRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Operate, cancellationToken);
        var now = clock.UtcNow;
        var batch = await LoadBatchAsync(batchId, cancellationToken);
        if (batch.Status != BatchStatus.Running)
        {
            throw new ConflictException($"Batch {batch.Number} is {batch.Status}; ingredients can only be dispensed while it is running.");
        }
        var ingredient = batch.Ingredients.FirstOrDefault(existing => existing.Id == batchIngredientId)
            ?? throw new NotFoundException("Ingredient", batchIngredientId);
        if (ingredient.ActualQuantity is not null)
        {
            throw new ConflictException($"{ingredient.MaterialCode} is already completed in batch {batch.Number}.");
        }

        var scale = await LoadScaleAsync(request.ScaleId, cancellationToken);
        scale.EnsureUsable(now);
        var grossWeight = request.GrossWeight;
        if (request.ReadGrossFromScale)
        {
            // The weight comes from the scale itself, so nobody can type a different number.
            var reading = await scaleReader.ReadAsync(scale, cancellationToken);
            if (!reading.IsStable)
            {
                throw new ConflictException($"The weight on scale {scale.Code} is still moving ({reading.Weight:0.####} {reading.UnitCode}). Wait until it is stable.");
            }
            if (!string.Equals(reading.UnitCode, scale.UnitCode, StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException($"Scale {scale.Code} shows {reading.UnitCode}, but it is set up for {scale.UnitCode}.");
            }
            grossWeight = reading.Weight;
        }
        var netQuantity = scale.NetWeight(grossWeight, request.TareWeight);

        var lotNumber = (request.LotNumber ?? string.Empty).Trim().ToUpperInvariant();
        await EnsureLotIsUsableAsync(ingredient, lotNumber, now, cancellationToken);

        var earlierRecords = (await RecordsOfBatchAsync(batchId, cancellationToken))
            .Where(record => record.BatchIngredientId == ingredient.Id)
            .ToList();
        if (earlierRecords.Any(record => !string.Equals(record.LotNumber, lotNumber, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException($"{ingredient.MaterialCode} is dispensed from lot {earlierRecords[0].LotNumber}; one ingredient uses one lot.");
        }
        var totalAfter = earlierRecords.Sum(record => record.NetQuantity) + netQuantity;
        if (totalAfter > ingredient.UpperLimit)
        {
            throw new ConflictException(
                $"{ingredient.MaterialCode}: {totalAfter:0.####} would be above the upper limit {ingredient.UpperLimit:0.####}. Material cannot be taken out of a batch; weigh a smaller amount.");
        }

        var record = new DispensingRecord(
            batch.Id, batch.Number, ingredient.Id, ingredient.MaterialCode, scale.Id, scale.Code,
            lotNumber, request.TareWeight, grossWeight, netQuantity, guard.ActorName, now);
        db.DispensingRecords.Add(record);
        earlierRecords.Add(record);
        // The weighed material leaves the stock of its lot in the same transaction as the weighing.
        await lotStock.ConsumeAsync(new DispensedLotUse(ingredient.MaterialCode, lotNumber, netQuantity, batch.Number), cancellationToken);

        if (request.Complete)
        {
            batch.WeighIngredient(ingredient.Id, totalAfter, lotNumber, request.DeviationNote);
        }
        audit.Record(
            AuditAction.BusinessEvent, nameof(DispensingRecord), record.Id.ToString(),
            $"Batch {batch.Number}: {netQuantity:0.####} {scale.UnitCode} {ingredient.MaterialCode} lot {lotNumber} weighed on {scale.Code}"
            + (request.Complete ? " (ingredient completed)" : string.Empty));
        await db.SaveChangesAsync(cancellationToken);
        return new DispenseResultDto(ToDto(record), ToLine(ingredient, earlierRecords));
    }

    public async Task<DispensingRecordDto> VerifyAsync(Guid recordId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Dispensing.Verify, cancellationToken);
        var record = await db.DispensingRecords.FirstOrDefaultAsync(existing => existing.Id == recordId, cancellationToken)
            ?? throw new NotFoundException("Weighing", recordId);
        record.Verify(guard.ActorName, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(DispensingRecord), record.Id.ToString(),
            $"Batch {record.BatchNumber}: weighing of {record.MaterialCode} confirmed");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(record);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task EnsureLotIsUsableAsync(BatchIngredient ingredient, string lotNumber, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (lotNumber.Length == 0)
        {
            throw new ValidationFailedException("lotNumber", "Scan or enter the lot number of the material.");
        }
        var lot = await db.MaterialLots.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.LotNumber == lotNumber && existing.MaterialId == ingredient.MaterialId, cancellationToken)
            ?? throw new ValidationFailedException("lotNumber", $"Lot {lotNumber} is not a lot of {ingredient.MaterialCode}.");
        if (lot.Status != LotStatus.Released)
        {
            throw new ConflictException($"Lot {lotNumber} is {lot.Status}; only released lots can be dispensed.");
        }
        if (lot.ExpiresOn is { } expiry && expiry < DateOnly.FromDateTime(now.UtcDateTime))
        {
            throw new ConflictException($"Lot {lotNumber} expired on {expiry:yyyy-MM-dd}.");
        }
    }

    private async Task<WeighingScale> LoadScaleAsync(Guid scaleId, CancellationToken cancellationToken) =>
        await db.WeighingScales.FirstOrDefaultAsync(scale => scale.Id == scaleId, cancellationToken)
            ?? throw new NotFoundException("Scale", scaleId);

    private async Task<Batch> LoadBatchAsync(Guid batchId, CancellationToken cancellationToken) =>
        await db.Batches.Include(batch => batch.Ingredients).FirstOrDefaultAsync(batch => batch.Id == batchId, cancellationToken)
            ?? throw new NotFoundException("Batch", batchId);

    private Task<List<DispensingRecord>> RecordsOfBatchAsync(Guid batchId, CancellationToken cancellationToken) =>
        db.DispensingRecords.Where(record => record.BatchId == batchId).ToListAsync(cancellationToken);

    private static DispensingLineDto ToLine(BatchIngredient ingredient, IReadOnlyCollection<DispensingRecord> allRecords)
    {
        var records = allRecords.Where(record => record.BatchIngredientId == ingredient.Id).ToList();
        var dispensed = records.Sum(record => record.NetQuantity);
        var progress = ingredient.ActualQuantity is not null ? DispensingProgress.Completed
            : records.Count == 0 ? DispensingProgress.NotStarted
            : dispensed >= ingredient.LowerLimit ? DispensingProgress.WithinTolerance
            : DispensingProgress.Partial;
        return new DispensingLineDto(
            ingredient.Id,
            ingredient.MaterialCode,
            ingredient.PlannedQuantity,
            ingredient.LowerLimit,
            ingredient.UpperLimit,
            dispensed,
            Math.Max(0, ingredient.PlannedQuantity - dispensed),
            records.Count,
            records.Count(record => !record.IsVerified),
            records.Select(record => record.LotNumber).FirstOrDefault() ?? ingredient.LotNumber,
            progress);
    }

    private static ScaleDto ToDto(WeighingScale scale) => new(
        scale.Id, scale.Code, scale.Name, scale.UnitCode, scale.Capacity, scale.Resolution, scale.CalibrationIntervalDays,
        scale.LastCalibratedAtUtc, scale.CalibrationDueAtUtc, scale.IsCalibrationCurrent(DateTimeOffset.UtcNow), scale.Location, scale.IsActive,
        scale.ConnectionType, scale.ConnectionAddress, scale.ConnectionPort, scale.BaudRate, scale.Protocol);

    private static DispensingRecordDto ToDto(DispensingRecord record) => new(
        record.Id, record.BatchIngredientId, record.MaterialCode, record.ScaleCode, record.LotNumber,
        record.TareWeight, record.GrossWeight, record.NetQuantity, record.WeighedBy, record.WeighedAtUtc, record.VerifiedBy, record.VerifiedAtUtc);
}
