using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Engineering;
using MES.Domain.Quality;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface ISpcService
{
    /// <summary>Characteristics that can be charted: inspection plan characteristics and routing checkpoints.</summary>
    Task<IReadOnlyList<SpcCharacteristicOptionDto>> CharacteristicsAsync(string? search, CancellationToken cancellationToken = default);

    /// <summary>Control charts and capability of one characteristic over time (live and archived data).</summary>
    Task<SpcAnalysisDto> AnalyseAsync(SpcRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistical process control over the recorded measurements. A characteristic is followed across plan versions
/// (same plan code and characteristic sequence) and routing revisions (same routing, operation number and
/// checkpoint sequence), so a new version does not restart its chart.
/// </summary>
internal sealed class SpcService(
    QualityData data,
    MeasurementReader measurementReader,
    IAccessGuard guard) : ISpcService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<SpcCharacteristicOptionDto>> CharacteristicsAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var options = new List<SpcCharacteristicOptionDto>();

        var planCharacteristics = await (from plan in Db.InspectionPlans.AsNoTracking()
                                         from characteristic in plan.Characteristics
                                         where plan.Status != InspectionPlanStatus.Draft
                                         select new
                                         {
                                             plan.Code,
                                             plan.PlanVersion,
                                             PlanName = plan.Name,
                                             characteristic.Id,
                                             characteristic.Sequence,
                                             characteristic.Name,
                                             characteristic.Type,
                                             characteristic.LowerLimit,
                                             characteristic.UpperLimit,
                                             characteristic.NominalValue,
                                         })
            .ToListAsync(cancellationToken);
        var latestPlanCharacteristics = planCharacteristics
            .GroupBy(characteristic => (characteristic.Code, characteristic.Sequence))
            .Select(group => group.OrderByDescending(characteristic => characteristic.PlanVersion).First());
        foreach (var characteristic in latestPlanCharacteristics)
        {
            options.Add(new SpcCharacteristicOptionDto(
                "Plan",
                characteristic.Id,
                $"{characteristic.Code} · {characteristic.Sequence} {characteristic.Name}",
                characteristic.Type,
                characteristic.LowerLimit,
                characteristic.UpperLimit,
                characteristic.NominalValue));
        }

        var checkpoints = await (from routing in Db.Routings.AsNoTracking()
                                 from revision in routing.Revisions
                                 from operation in revision.Operations
                                 from checkpoint in operation.Checkpoints
                                 select new
                                 {
                                     RoutingCode = routing.Code,
                                     RoutingId = routing.Id,
                                     revision.RevisionCode,
                                     revision.CreatedAtUtc,
                                     operation.OperationNumber,
                                     checkpoint.Id,
                                     checkpoint.Sequence,
                                     checkpoint.Characteristic,
                                     checkpoint.Type,
                                     checkpoint.LowerLimit,
                                     checkpoint.UpperLimit,
                                     checkpoint.NominalValue,
                                 })
            .ToListAsync(cancellationToken);
        var latestCheckpoints = checkpoints
            .GroupBy(checkpoint => (checkpoint.RoutingId, checkpoint.OperationNumber, checkpoint.Sequence))
            .Select(group => group.OrderByDescending(checkpoint => checkpoint.CreatedAtUtc).First());
        foreach (var checkpoint in latestCheckpoints)
        {
            options.Add(new SpcCharacteristicOptionDto(
                "Checkpoint",
                checkpoint.Id,
                $"{checkpoint.RoutingCode} · op {checkpoint.OperationNumber} · {checkpoint.Sequence} {checkpoint.Characteristic}",
                ToCharacteristicType(checkpoint.Type),
                checkpoint.LowerLimit,
                checkpoint.UpperLimit,
                checkpoint.NominalValue));
        }

        IEnumerable<SpcCharacteristicOptionDto> filtered = options;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = options.Where(option => option.Label.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        return filtered.OrderBy(option => option.Label).Take(500).ToList();
    }

    public async Task<SpcAnalysisDto> AnalyseAsync(SpcRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        if (request.InspectionCharacteristicId is null == request.QualityCheckpointId is null)
        {
            throw new ValidationFailedException("characteristic", "Choose either a plan characteristic or a routing checkpoint.");
        }
        if (request.SubgroupSize < 1 || request.SubgroupSize > StatisticalProcessControl.LargestSubgroup)
        {
            throw new ValidationFailedException(
                "subgroupSize",
                $"The subgroup size must be between 1 and {StatisticalProcessControl.LargestSubgroup}.");
        }
        var maximumValues = Math.Clamp(request.MaximumValues, 10, 5000);
        if (request.InspectionCharacteristicId is { } inspectionCharacteristicId)
        {
            return await AnalysePlanCharacteristicAsync(inspectionCharacteristicId, request, maximumValues, cancellationToken);
        }
        return await AnalyseCheckpointAsync(request.QualityCheckpointId!.Value, request, maximumValues, cancellationToken);
    }

    // ---- plan characteristics -------------------------------------------------------------------

    private async Task<SpcAnalysisDto> AnalysePlanCharacteristicAsync(
        Guid inspectionCharacteristicId,
        SpcRequest request,
        int maximumValues,
        CancellationToken cancellationToken)
    {
        var selected = await (from plan in Db.InspectionPlans.AsNoTracking()
                              from planCharacteristic in plan.Characteristics
                              where planCharacteristic.Id == inspectionCharacteristicId
                              select new { plan.Code, Characteristic = planCharacteristic })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Inspection characteristic", inspectionCharacteristicId);
        var characteristic = selected.Characteristic;
        var siblingIds = await (from plan in Db.InspectionPlans.AsNoTracking()
                                from sibling in plan.Characteristics
                                where plan.Code == selected.Code && sibling.Sequence == characteristic.Sequence
                                select sibling.Id)
            .ToListAsync(cancellationToken);
        var title = $"{selected.Code} · {characteristic.Sequence} {characteristic.Name}";

        if (characteristic.Type != CharacteristicType.Variable)
        {
            var results = await (from inspectionLot in Db.InspectionLots.AsNoTracking()
                                 from result in inspectionLot.Results
                                 where result.InspectionCharacteristicId != null
                                     && siblingIds.Contains(result.InspectionCharacteristicId.Value)
                                     && result.Verdict != null
                                     && (request.FromUtc == null || result.RecordedAtUtc >= request.FromUtc)
                                     && (request.ToUtc == null || result.RecordedAtUtc <= request.ToUtc)
                                 orderby result.RecordedAtUtc descending
                                 select new
                                 {
                                     result.InspectedCount,
                                     result.DefectiveCount,
                                     result.RecordedAtUtc,
                                     inspectionLot.Number,
                                 })
                .Take(maximumValues)
                .ToListAsync(cancellationToken);
            var samples = results
                .OrderBy(result => result.RecordedAtUtc)
                .Select(result => new SpcAttributeSample(
                    result.InspectedCount,
                    result.DefectiveCount,
                    result.RecordedAtUtc ?? DateTimeOffset.MinValue,
                    result.Number))
                .ToList();
            return AttributeAnalysis(title, characteristic.Type, samples);
        }

        var rows = new List<MeasurementRow>();
        foreach (var siblingId in siblingIds)
        {
            var siblingRows = await measurementReader.ReadAsync(
                new QualityMeasurementQuery(Guid.Empty, siblingId, null, null, null, request.FromUtc, request.ToUtc, true, maximumValues),
                cancellationToken);
            rows.AddRange(siblingRows);
        }
        return VariableAnalysis(
            title,
            characteristic.LowerLimit,
            characteristic.UpperLimit,
            characteristic.NominalValue,
            rows,
            request.SubgroupSize,
            maximumValues);
    }

    // ---- routing checkpoints --------------------------------------------------------------------

    private async Task<SpcAnalysisDto> AnalyseCheckpointAsync(
        Guid qualityCheckpointId,
        SpcRequest request,
        int maximumValues,
        CancellationToken cancellationToken)
    {
        var selected = await (from routing in Db.Routings.AsNoTracking()
                              from revision in routing.Revisions
                              from operation in revision.Operations
                              from routingCheckpoint in operation.Checkpoints
                              where routingCheckpoint.Id == qualityCheckpointId
                              select new
                              {
                                  RoutingId = routing.Id,
                                  RoutingCode = routing.Code,
                                  operation.OperationNumber,
                                  Checkpoint = routingCheckpoint,
                              })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Quality checkpoint", qualityCheckpointId);
        var checkpoint = selected.Checkpoint;
        var siblingIds = await (from routing in Db.Routings.AsNoTracking()
                                from revision in routing.Revisions
                                from operation in revision.Operations
                                from sibling in operation.Checkpoints
                                where routing.Id == selected.RoutingId
                                    && operation.OperationNumber == selected.OperationNumber
                                    && sibling.Sequence == checkpoint.Sequence
                                select sibling.Id)
            .ToListAsync(cancellationToken);
        var title = $"{selected.RoutingCode} · op {selected.OperationNumber} · {checkpoint.Sequence} {checkpoint.Characteristic}";
        var rows = new List<MeasurementRow>();
        foreach (var siblingId in siblingIds)
        {
            var siblingRows = await measurementReader.ReadAsync(
                new QualityMeasurementQuery(Guid.Empty, null, siblingId, null, null, request.FromUtc, request.ToUtc, true, maximumValues),
                cancellationToken);
            rows.AddRange(siblingRows);
        }
        var characteristicType = ToCharacteristicType(checkpoint.Type);
        if (characteristicType != CharacteristicType.Variable)
        {
            // Each order operation is one sample: recordings and how many of them failed.
            var samples = rows
                .GroupBy(row => row.Measurement.OrderOperationId)
                .Select(group => new SpcAttributeSample(
                    group.Count(),
                    group.Count(row => !row.Measurement.IsConforming),
                    group.Max(row => row.Measurement.RecordedAtUtc),
                    null))
                .OrderBy(sample => sample.TimestampUtc)
                .ToList();
            return AttributeAnalysis(title, characteristicType, samples);
        }
        return VariableAnalysis(
            title,
            checkpoint.LowerLimit,
            checkpoint.UpperLimit,
            checkpoint.NominalValue,
            rows,
            request.SubgroupSize,
            maximumValues);
    }

    // ---- analysis -------------------------------------------------------------------------------

    private static SpcAnalysisDto VariableAnalysis(
        string title,
        decimal? lowerLimit,
        decimal? upperLimit,
        decimal? nominalValue,
        IReadOnlyList<MeasurementRow> rows,
        int subgroupSize,
        int maximumValues)
    {
        var newestRows = rows
            .Where(row => row.Measurement.Value is not null)
            .OrderByDescending(row => row.Measurement.RecordedAtUtc)
            .ThenByDescending(row => row.Measurement.SampleNumber)
            .Take(maximumValues)
            .OrderBy(row => row.Measurement.RecordedAtUtc)
            .ThenBy(row => row.Measurement.SampleNumber)
            .ToList();
        var archivedCount = newestRows.Count(row => row.IsArchived);
        var values = newestRows
            .Select(row => new SpcValue(
                (double)row.Measurement.Value!.Value,
                row.Measurement.RecordedAtUtc,
                row.Measurement.SerialNumber))
            .ToList();
        var minimumValues = subgroupSize == 1 ? StatisticalProcessControl.MinimumValueCount : 2 * subgroupSize;
        if (values.Count < minimumValues)
        {
            return new SpcAnalysisDto(
                title,
                CharacteristicType.Variable,
                lowerLimit,
                upperLimit,
                nominalValue,
                values.Count,
                archivedCount,
                null,
                null,
                $"Not enough values yet: {values.Count} recorded, at least {minimumValues} needed for subgroups of {subgroupSize}.");
        }
        var analysis = StatisticalProcessControl.AnalyseVariable(
            values,
            subgroupSize,
            lowerLimit is { } lower ? (double)lower : null,
            upperLimit is { } upper ? (double)upper : null);
        return new SpcAnalysisDto(
            title,
            CharacteristicType.Variable,
            lowerLimit,
            upperLimit,
            nominalValue,
            values.Count,
            archivedCount,
            analysis,
            null,
            null);
    }

    private static SpcAnalysisDto AttributeAnalysis(
        string title,
        CharacteristicType type,
        IReadOnlyList<SpcAttributeSample> samples)
    {
        var usableSamples = samples.Where(sample => sample.InspectedCount > 0).ToList();
        if (usableSamples.Count < 2)
        {
            return new SpcAnalysisDto(
                title,
                type,
                null,
                null,
                null,
                usableSamples.Count,
                0,
                null,
                null,
                "At least two recorded inspections are needed for a p-chart.");
        }
        var chart = StatisticalProcessControl.ProportionDefective(usableSamples);
        return new SpcAnalysisDto(title, type, null, null, null, usableSamples.Count, 0, null, chart, null);
    }

    private static CharacteristicType ToCharacteristicType(CheckpointType checkpointType)
    {
        switch (checkpointType)
        {
            case CheckpointType.Variable:
                return CharacteristicType.Variable;
            case CheckpointType.Visual:
                return CharacteristicType.Visual;
            default:
                return CharacteristicType.Attribute;
        }
    }
}
