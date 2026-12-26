using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ShopSupport;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ShopSupport;

public interface ITimeLaborService
{
    Task<ActivityCodeDto> CreateActivityCodeAsync(CreateActivityCodeRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ActivityCodeDto>> ListActivityCodesAsync(CancellationToken cancellationToken = default);
    Task<ActivityCodeDto> DeactivateActivityCodeAsync(Guid activityCodeId, CancellationToken cancellationToken = default);
    Task<AttendanceDto> ClockInAsync(ClockInRequest request, CancellationToken cancellationToken = default);
    Task<AttendanceDto> ClockOutAsync(CancellationToken cancellationToken = default);
    Task<AttendanceDto?> CurrentAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<AttendanceDto>> ListAsync(PageRequest page, AttendanceFilter filter, CancellationToken cancellationToken = default);
    Task<AttendanceDto> CorrectAsync(Guid attendanceId, CorrectAttendanceRequest request, CancellationToken cancellationToken = default);
    Task<AttendanceDto> ApproveAsync(Guid attendanceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimesheetRowDto>> TimesheetAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);
}

/// <summary>
/// Time and labor: people clock in on an order or an indirect activity and out again; a supervisor can correct a
/// forgotten clock-out and approves the time (not their own). The timesheet separates direct and indirect time.
/// </summary>
internal sealed class TimeLaborService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : ITimeLaborService
{
    public async Task<ActivityCodeDto> CreateActivityCodeAsync(CreateActivityCodeRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Manage, cancellationToken);
        var activityCode = new ActivityCode(request.Code, request.Name, request.IsProductive);
        if (await db.ActivityCodes.AnyAsync(existing => existing.Code == activityCode.Code, cancellationToken))
        {
            throw new ConflictException($"Activity code {activityCode.Code} already exists.");
        }
        db.ActivityCodes.Add(activityCode);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(activityCode);
    }

    public async Task<IReadOnlyList<ActivityCodeDto>> ListActivityCodesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Read, cancellationToken);
        var codes = await db.ActivityCodes.AsNoTracking().OrderBy(code => code.Code).ToListAsync(cancellationToken);
        return codes.Select(ToDto).ToList();
    }

    public async Task<ActivityCodeDto> DeactivateActivityCodeAsync(Guid activityCodeId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Manage, cancellationToken);
        var activityCode = await db.ActivityCodes.FirstOrDefaultAsync(existing => existing.Id == activityCodeId, cancellationToken)
            ?? throw new NotFoundException(nameof(ActivityCode), activityCodeId);
        activityCode.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(activityCode);
    }

    public async Task<AttendanceDto> ClockInAsync(ClockInRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Clock, cancellationToken);
        if (request.ActivityCodeId is null && string.IsNullOrWhiteSpace(request.ProductionOrderNumber))
        {
            throw new ValidationFailedException("activityCodeId", "Choose an activity or enter a production order number.");
        }
        if (request.ActivityCodeId is { } activityCodeId)
        {
            var codeIsActive = await db.ActivityCodes.AnyAsync(code => code.Id == activityCodeId && code.IsActive, cancellationToken);
            if (!codeIsActive)
            {
                throw new ValidationFailedException("activityCodeId", "The activity does not exist or is no longer in use.");
            }
        }
        var userName = guard.ActorName;
        var now = clock.UtcNow;

        // Clocking in while still clocked in on something else closes that record at this moment.
        var openRecord = await db.AttendanceRecords.FirstOrDefaultAsync(
            record => record.UserName == userName && record.Status == AttendanceStatus.Open, cancellationToken);
        openRecord?.ClockOut(now);

        var record = new AttendanceRecord(userName, request.PlantId, request.ActivityCodeId, request.ProductionOrderNumber, now);
        db.AttendanceRecords.Add(record);
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([record], cancellationToken)).Single();
    }

    public async Task<AttendanceDto> ClockOutAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Clock, cancellationToken);
        var userName = guard.ActorName;
        var openRecord = await db.AttendanceRecords.FirstOrDefaultAsync(
            record => record.UserName == userName && record.Status == AttendanceStatus.Open, cancellationToken)
            ?? throw new ConflictException("You are not clocked in.");
        openRecord.ClockOut(clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([openRecord], cancellationToken)).Single();
    }

    public async Task<AttendanceDto?> CurrentAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Clock, cancellationToken);
        var userName = guard.ActorName;
        var openRecord = await db.AttendanceRecords.AsNoTracking().FirstOrDefaultAsync(
            record => record.UserName == userName && record.Status == AttendanceStatus.Open, cancellationToken);
        return openRecord is null ? null : (await ToDtosAsync([openRecord], cancellationToken)).Single();
    }

    public async Task<PagedResult<AttendanceDto>> ListAsync(PageRequest page, AttendanceFilter filter, CancellationToken cancellationToken = default)
    {
        // Everybody sees their own records; seeing others needs the supervisor right.
        var canSeeAll = await guard.HasAsync(Permissions.TimeLabor.Approve, cancellationToken);
        if (!canSeeAll)
        {
            await guard.DemandAsync(Permissions.TimeLabor.Clock, cancellationToken);
        }
        var records = db.AttendanceRecords.AsNoTracking();
        if (!canSeeAll)
        {
            var ownName = guard.ActorName;
            records = records.Where(record => record.UserName == ownName);
        }
        else if (!string.IsNullOrWhiteSpace(filter.UserName))
        {
            var userName = filter.UserName;
            records = records.Where(record => record.UserName == userName);
        }
        if (filter.Status is { } status)
        {
            records = records.Where(record => record.Status == status);
        }
        if (filter.FromUtc is { } fromUtc)
        {
            records = records.Where(record => record.ClockInUtc >= fromUtc);
        }
        if (filter.ToUtc is { } toUtc)
        {
            records = records.Where(record => record.ClockInUtc <= toUtc);
        }
        var total = await records.CountAsync(cancellationToken);
        var pageOfRecords = await records.OrderByDescending(record => record.ClockInUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<AttendanceDto>(await ToDtosAsync(pageOfRecords, cancellationToken), total, page.SafePage, page.SafePageSize);
    }

    public async Task<AttendanceDto> CorrectAsync(Guid attendanceId, CorrectAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Approve, cancellationToken);
        var record = await LoadAsync(attendanceId, cancellationToken);
        record.Correct(request.ClockInUtc, request.ClockOutUtc, request.Reason);
        audit.Record(AuditAction.BusinessEvent, nameof(AttendanceRecord), record.Id.ToString(), $"Attendance of {record.UserName} corrected: {request.Reason}");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([record], cancellationToken)).Single();
    }

    public async Task<AttendanceDto> ApproveAsync(Guid attendanceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Approve, cancellationToken);
        var record = await LoadAsync(attendanceId, cancellationToken);
        record.Approve(guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(AttendanceRecord), record.Id.ToString(), $"Attendance of {record.UserName} approved");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([record], cancellationToken)).Single();
    }

    public async Task<IReadOnlyList<TimesheetRowDto>> TimesheetAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.TimeLabor.Approve, cancellationToken);
        var now = clock.UtcNow;
        var periodEnd = toUtc ?? now;
        var periodStart = fromUtc ?? periodEnd.AddDays(-7);
        var records = await db.AttendanceRecords.AsNoTracking()
            .Where(record => record.ClockInUtc >= periodStart && record.ClockInUtc <= periodEnd)
            .ToListAsync(cancellationToken);
        var productiveCodeIds = (await db.ActivityCodes.AsNoTracking().Where(code => code.IsProductive).Select(code => code.Id).ToListAsync(cancellationToken)).ToHashSet();

        // Time on a production order counts as direct time; time on an activity code counts as the code says.
        bool IsProductive(AttendanceRecord record) => record.ActivityCodeId is { } id ? productiveCodeIds.Contains(id) : true;

        return records
            .GroupBy(record => record.UserName)
            .Select(group =>
            {
                var productive = group.Where(IsProductive).Sum(record => record.Minutes(now));
                var indirect = group.Where(record => !IsProductive(record)).Sum(record => record.Minutes(now));
                return new TimesheetRowDto(
                    group.Key,
                    Math.Round(productive, 1),
                    Math.Round(indirect, 1),
                    Math.Round(productive + indirect, 1),
                    group.Count(),
                    group.Count(record => record.Status != AttendanceStatus.Approved));
            })
            .OrderBy(row => row.UserName)
            .ToList();
    }

    private async Task<AttendanceRecord> LoadAsync(Guid attendanceId, CancellationToken cancellationToken)
    {
        return await db.AttendanceRecords.FirstOrDefaultAsync(existing => existing.Id == attendanceId, cancellationToken)
            ?? throw new NotFoundException(nameof(AttendanceRecord), attendanceId);
    }

    private static ActivityCodeDto ToDto(ActivityCode code) => new(code.Id, code.Code, code.Name, code.IsProductive, code.IsActive);

    private async Task<List<AttendanceDto>> ToDtosAsync(IReadOnlyList<AttendanceRecord> records, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var codeIds = records.Where(record => record.ActivityCodeId != null).Select(record => record.ActivityCodeId!.Value).Distinct().ToList();
        var codes = await db.ActivityCodes.AsNoTracking().Where(code => codeIds.Contains(code.Id)).ToDictionaryAsync(code => code.Id, cancellationToken);
        return records
            .Select(record =>
            {
                ActivityCode? code = record.ActivityCodeId is { } id ? codes.GetValueOrDefault(id) : null;
                return new AttendanceDto(
                    record.Id,
                    record.UserName,
                    record.ActivityCodeId,
                    code?.Code,
                    code?.Name,
                    code?.IsProductive ?? true,
                    record.ProductionOrderNumber,
                    record.ClockInUtc,
                    record.ClockOutUtc,
                    Math.Round(record.Minutes(now), 1),
                    record.Status,
                    record.ApprovedBy,
                    record.CorrectionReason);
            })
            .ToList();
    }
}
