using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Machines;
using MES.Domain.ReasonCodes;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ReasonCodes;

public interface IDowntimeReasonService
{
    /// <summary>Periods in which machines were down or idle, newest first, with the reason when one was given.</summary>
    Task<IReadOnlyList<DowntimePeriodDto>> PeriodsAsync(
        Guid? machineId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        bool onlyWithoutReason,
        CancellationToken cancellationToken = default);

    /// <summary>Gives a machine stop its reason (reasoncodes.record). A quality rule of the code raises a nonconformance.</summary>
    Task<DowntimePeriodDto> AssignAsync(AssignDowntimeReasonRequest request, CancellationToken cancellationToken = default);
}

internal sealed class DowntimeReasonService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IReasonCodeRecorder recorder) : IDowntimeReasonService
{
    private const string SourceType = nameof(MachineStateRecord);
    private const int MostPeriods = 500;

    public async Task<IReadOnlyList<DowntimePeriodDto>> PeriodsAsync(
        Guid? machineId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        bool onlyWithoutReason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var records = db.MachineStateRecords
            .AsNoTracking()
            .Where(record => record.State == MachineState.Down || record.State == MachineState.Idle);
        if (machineId is { } wantedMachineId)
        {
            records = records.Where(record => record.MachineId == wantedMachineId);
        }
        if (fromUtc is { } from)
        {
            records = records.Where(record => record.EndUtc == null || record.EndUtc >= from);
        }
        if (toUtc is { } to)
        {
            records = records.Where(record => record.StartUtc < to);
        }
        var found = await records
            .OrderByDescending(record => record.StartUtc)
            .Take(MostPeriods)
            .ToListAsync(cancellationToken);
        var recordIds = found.Select(record => (Guid?)record.Id).ToList();
        var reasonByRecord = await db.ReasonCodeUsages
            .AsNoTracking()
            .Where(usage => usage.SourceType == SourceType && recordIds.Contains(usage.SourceId))
            .Select(usage => new { usage.SourceId, usage.Code, usage.Name })
            .ToListAsync(cancellationToken);
        var reasonLookup = reasonByRecord
            .Where(row => row.SourceId is not null)
            .GroupBy(row => row.SourceId!.Value)
            .ToDictionary(group => group.Key, group => group.First());
        var machineIds = found.Select(record => record.MachineId).Distinct().ToList();
        var machineCodes = await db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var now = clock.UtcNow;
        var periods = new List<DowntimePeriodDto>();
        foreach (var record in found)
        {
            reasonLookup.TryGetValue(record.Id, out var reason);
            if (onlyWithoutReason && reason is not null)
            {
                continue;
            }
            periods.Add(ToDto(record, machineCodes.GetValueOrDefault(record.MachineId, "?"), reason?.Code, reason?.Name, now));
        }
        return periods;
    }

    public async Task<DowntimePeriodDto> AssignAsync(
        AssignDowntimeReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Record, cancellationToken);
        var record = await db.MachineStateRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == request.StateRecordId, cancellationToken)
            ?? throw new NotFoundException("Machine state period", request.StateRecordId);
        if (record.State is not (MachineState.Down or MachineState.Idle or MachineState.Setup or MachineState.Offline))
        {
            throw new ValidationFailedException("stateRecordId", $"The machine was {record.State} in this period; a reason is only given for a stop.");
        }
        var machine = await db.Machines
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == record.MachineId, cancellationToken)
            ?? throw new NotFoundException("Machine", record.MachineId);

        var previous = await db.ReasonCodeUsages
            .Where(usage => usage.SourceType == SourceType && usage.SourceId == record.Id)
            .ToListAsync(cancellationToken);
        if (previous.Any(usage => usage.NonconformanceId != null))
        {
            throw new ConflictException("This stop already raised a quality case from its reason; it cannot be given another reason.");
        }
        db.ReasonCodeUsages.RemoveRange(previous);

        var now = clock.UtcNow;
        var minutes = (decimal)Math.Round(record.MinutesWithin(record.StartUtc, record.EndUtc ?? now), 2);
        var resolution = await recorder.RecordAsync(
            new ReasonCapture(
                ReasonContext.MachineDowntime,
                request.ReasonCode,
                request.Comment,
                new ReasonEventFacts(
                    Minutes: minutes,
                    MachineId: record.MachineId,
                    SourceType: SourceType,
                    SourceId: record.Id)),
            cancellationToken);
        if (resolution.ReasonCodeId is null)
        {
            throw new ValidationFailedException("reasonCode", "Choose a reason code.");
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MachineStateRecord),
            record.Id.ToString(),
            $"Machine {machine.Code}: stop of {minutes:0.#} minutes explained as {request.ReasonCode?.Trim().ToUpperInvariant()}");
        await db.SaveChangesAsync(cancellationToken);

        var periods = await PeriodsAsync(record.MachineId, record.StartUtc, record.EndUtc, false, cancellationToken);
        return periods.First(period => period.StateRecordId == record.Id);
    }

    private static DowntimePeriodDto ToDto(
        MachineStateRecord record,
        string machineCode,
        string? reasonCode,
        string? reasonName,
        DateTimeOffset now)
    {
        var minutes = (decimal)Math.Round(record.MinutesWithin(record.StartUtc, record.EndUtc ?? now), 2);
        return new DowntimePeriodDto(
            record.Id,
            record.MachineId,
            machineCode,
            record.State.ToString(),
            record.StartUtc,
            record.EndUtc,
            minutes,
            reasonCode,
            reasonName);
    }
}
