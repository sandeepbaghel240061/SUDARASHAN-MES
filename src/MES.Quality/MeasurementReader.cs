using MES.Application.Abstractions;
using MES.Domain.Quality;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

/// <summary>A measurement read from the live database (PDS) or the historical database (ODS).</summary>
internal sealed record MeasurementRow(ArchivedQualityMeasurement Measurement, bool IsArchived);

/// <summary>
/// Reads quality measurements from the live database (PDS) and, when the live rows do not fill the request, from the
/// historical database (ODS) where measurements older than the live retention period are kept.
/// </summary>
internal sealed class MeasurementReader(
    IApplicationDbContext dbContext,
    IQualityHistoryArchive archive,
    ICurrentUser currentUser)
{
    /// <summary>Newest first, at most <see cref="QualityMeasurementQuery.MaximumRows"/> rows.</summary>
    public async Task<IReadOnlyList<MeasurementRow>> ReadAsync(
        QualityMeasurementQuery query,
        CancellationToken cancellationToken)
    {
        var maximumRows = Math.Clamp(query.MaximumRows, 1, 10000);
        var liveMeasurements = dbContext.QualityMeasurements.AsNoTracking();
        if (query.InspectionCharacteristicId is { } inspectionCharacteristicId)
        {
            liveMeasurements = liveMeasurements.Where(
                measurement => measurement.InspectionCharacteristicId == inspectionCharacteristicId);
        }
        if (query.QualityCheckpointId is { } qualityCheckpointId)
        {
            liveMeasurements = liveMeasurements.Where(measurement => measurement.QualityCheckpointId == qualityCheckpointId);
        }
        if (query.InspectionLotId is { } inspectionLotId)
        {
            liveMeasurements = liveMeasurements.Where(measurement => measurement.InspectionLotId == inspectionLotId);
        }
        if (query.OrderOperationId is { } orderOperationId)
        {
            liveMeasurements = liveMeasurements.Where(measurement => measurement.OrderOperationId == orderOperationId);
        }
        if (query.FromUtc is { } fromUtc)
        {
            liveMeasurements = liveMeasurements.Where(measurement => measurement.RecordedAtUtc >= fromUtc);
        }
        if (query.ToUtc is { } toUtc)
        {
            liveMeasurements = liveMeasurements.Where(measurement => measurement.RecordedAtUtc <= toUtc);
        }
        if (query.ValidOnly)
        {
            liveMeasurements = liveMeasurements.Where(measurement => measurement.IsValid);
        }
        var liveRows = await liveMeasurements
            .OrderByDescending(measurement => measurement.RecordedAtUtc)
            .ThenByDescending(measurement => measurement.SampleNumber)
            .Take(maximumRows)
            .ToListAsync(cancellationToken);
        var rows = liveRows.Select(measurement => new MeasurementRow(ToRecord(measurement), false)).ToList();

        var liveRowsFillTheRequest = liveRows.Count >= maximumRows;
        if (archive.IsConfigured && !liveRowsFillTheRequest && currentUser.TenantId is { } tenantId)
        {
            var archivedRows = await archive.MeasurementsAsync(
                query with { TenantId = tenantId, MaximumRows = maximumRows - liveRows.Count },
                cancellationToken);
            var liveIds = liveRows.Select(measurement => measurement.Id).ToHashSet();
            foreach (var archivedRow in archivedRows)
            {
                if (!liveIds.Contains(archivedRow.Id))
                {
                    rows.Add(new MeasurementRow(archivedRow, true));
                }
            }
        }
        return rows
            .OrderByDescending(row => row.Measurement.RecordedAtUtc)
            .ThenByDescending(row => row.Measurement.SampleNumber)
            .Take(maximumRows)
            .ToList();
    }

    public static ArchivedQualityMeasurement ToRecord(QualityMeasurement measurement)
    {
        return new ArchivedQualityMeasurement(
            measurement.Id,
            measurement.TenantId,
            measurement.Source.ToString(),
            measurement.MaterialId,
            measurement.PlantId,
            measurement.InspectionLotId,
            measurement.InspectionResultId,
            measurement.InspectionCharacteristicId,
            measurement.ProductionOrderId,
            measurement.OrderOperationId,
            measurement.QualityCheckpointId,
            measurement.MachineId,
            measurement.CharacteristicName,
            measurement.LowerLimit,
            measurement.UpperLimit,
            measurement.SampleNumber,
            measurement.Value,
            measurement.IsConforming,
            measurement.SerialNumber,
            measurement.DefectCodeId,
            measurement.Comment,
            measurement.IsValid,
            measurement.RecordedAtUtc,
            measurement.RecordedBy);
    }

    public static MeasurementDto ToDto(MeasurementRow row)
    {
        var measurement = row.Measurement;
        return new MeasurementDto(
            measurement.Id,
            measurement.CharacteristicName,
            measurement.SampleNumber,
            measurement.Value,
            measurement.IsConforming,
            measurement.SerialNumber,
            measurement.Comment,
            measurement.IsValid,
            measurement.RecordedAtUtc,
            measurement.RecordedBy,
            row.IsArchived);
    }
}
