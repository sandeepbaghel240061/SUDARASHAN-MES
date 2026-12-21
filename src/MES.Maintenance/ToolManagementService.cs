using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Maintenance;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Maintenance;

public interface IToolManagementService
{
    Task<PagedResult<ManagedToolDto>> ListAsync(PageRequest page, ToolFilter filter, CancellationToken cancellationToken = default);

    Task<ManagedToolDto> GetAsync(Guid toolId, CancellationToken cancellationToken = default);

    /// <summary>Tool, its recent usage (live and archived), calibrations and maintenance work orders.</summary>
    Task<ToolHistoryDto> HistoryAsync(Guid toolId, CancellationToken cancellationToken = default);

    /// <summary>Life limit, torque range and calibration interval (maintenance.plan).</summary>
    Task<ManagedToolDto> ConfigureAsync(Guid toolId, ToolManagementRequest request, CancellationToken cancellationToken = default);

    /// <summary>Mounts the tool on a machine or work center, or takes it back to the crib (maintenance.tools).</summary>
    Task<ManagedToolDto> AssignAsync(Guid toolId, ToolAssignmentRequest request, CancellationToken cancellationToken = default);

    /// <summary>After a regrind or a new cutting edge the life counts again from zero (maintenance.tools).</summary>
    Task<ManagedToolDto> ResetLifeAsync(Guid toolId, ResetToolLifeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks whether a scanned tool (by code or serial number) may be used now.</summary>
    Task<ToolValidationDto> ValidateAsync(string codeOrSerialNumber, CancellationToken cancellationToken = default);
}

/// <summary>Tool management: life, usage, torque tools, calibration state, assignment and validation.</summary>
internal sealed class ToolManagementService(
    MaintenanceData data,
    IAccessGuard guard,
    IAuditTrail audit,
    ICurrentUser currentUser,
    IToolUsageArchive toolUsageArchive) : IToolManagementService
{
    private const int UsageHistoryRows = 200;

    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<ManagedToolDto>> ListAsync(
        PageRequest page,
        ToolFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var tools = Db.Tools.AsNoTracking();
        if (!filter.IncludeRetired)
        {
            tools = tools.Where(tool => tool.Status != ToolStatus.Retired);
        }
        if (!string.IsNullOrWhiteSpace(filter.ToolType))
        {
            var toolType = filter.ToolType.Trim();
            tools = tools.Where(tool => tool.ToolType == toolType);
        }
        if (filter.MachineId is { } machineId)
        {
            tools = tools.Where(tool => tool.AssignedMachineId == machineId);
        }
        if (filter.TorqueToolsOnly)
        {
            tools = tools.Where(tool => tool.IsTorqueTool);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            tools = tools.Where(tool => EF.Functions.Like(tool.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(tool.Name.ToUpper(), pattern, "\\")
                || (tool.SerialNumber != null && EF.Functions.Like(tool.SerialNumber.ToUpper(), pattern, "\\")));
        }
        List<Tool> pageOfTools;
        int totalCount;
        if (filter.ProblemsOnly)
        {
            // Problems depend on today's date and the life counters: worked out in memory.
            var today = data.Today;
            var allMatching = await tools.OrderBy(tool => tool.Code).ToListAsync(cancellationToken);
            var withProblems = allMatching
                .Where(tool => tool.UsageProblems(today).Count > 0 || tool.IsLifeWarning)
                .ToList();
            totalCount = withProblems.Count;
            pageOfTools = withProblems.Skip(page.Skip).Take(page.SafePageSize).ToList();
        }
        else
        {
            totalCount = await tools.CountAsync(cancellationToken);
            pageOfTools = await tools
                .OrderBy(tool => tool.Code)
                .Skip(page.Skip)
                .Take(page.SafePageSize)
                .ToListAsync(cancellationToken);
        }
        var rows = await MapAsync(pageOfTools, cancellationToken);
        return new PagedResult<ManagedToolDto>(rows, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<ManagedToolDto> GetAsync(Guid toolId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var tool = await Db.Tools.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == toolId, cancellationToken)
            ?? throw new NotFoundException("Tool", toolId);
        return (await MapAsync([tool], cancellationToken))[0];
    }

    public async Task<ToolHistoryDto> HistoryAsync(Guid toolId, CancellationToken cancellationToken = default)
    {
        var toolDto = await GetAsync(toolId, cancellationToken);
        var liveUsage = await Db.ToolUsageRecords
            .AsNoTracking()
            .Where(usage => usage.ToolId == toolId)
            .OrderByDescending(usage => usage.RecordedAtUtc)
            .Take(UsageHistoryRows)
            .ToListAsync(cancellationToken);
        var usage = liveUsage
            .Select(record => new ToolUsageDto(
                record.Id,
                record.Quantity,
                record.UsageCountAfter,
                record.ProductionOrderId,
                record.OrderNumber,
                record.OperationNumber,
                record.RecordedAtUtc,
                record.RecordedBy,
                false))
            .ToList();
        var liveRowsFillTheList = usage.Count >= UsageHistoryRows;
        if (toolUsageArchive.IsConfigured && !liveRowsFillTheList && currentUser.TenantId is { } tenantId)
        {
            var archivedUsage = await toolUsageArchive.UsageAsync(
                tenantId,
                toolId,
                UsageHistoryRows - usage.Count,
                cancellationToken);
            var liveIds = usage.Select(row => row.Id).ToHashSet();
            foreach (var archivedRecord in archivedUsage)
            {
                if (liveIds.Contains(archivedRecord.Id))
                {
                    continue;
                }
                usage.Add(new ToolUsageDto(
                    archivedRecord.Id,
                    archivedRecord.Quantity,
                    archivedRecord.UsageCountAfter,
                    archivedRecord.ProductionOrderId,
                    archivedRecord.OrderNumber,
                    archivedRecord.OperationNumber,
                    archivedRecord.RecordedAtUtc,
                    archivedRecord.RecordedBy,
                    true));
            }
        }
        var calibrations = await Db.CalibrationRecords
            .AsNoTracking()
            .Include(record => record.Points)
            .Where(record => record.ToolId == toolId)
            .OrderByDescending(record => record.CalibratedOn)
            .Take(100)
            .ToListAsync(cancellationToken);
        var workOrders = await Db.MaintenanceWorkOrders
            .AsNoTracking()
            .Where(workOrder => workOrder.ToolId == toolId)
            .OrderByDescending(workOrder => workOrder.ReportedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
        return new ToolHistoryDto(
            toolDto,
            usage.OrderByDescending(row => row.RecordedAtUtc).ToList(),
            await data.CalibrationSummariesAsync(calibrations, cancellationToken),
            await data.WorkOrderSummariesAsync(workOrders, cancellationToken));
    }

    public async Task<ManagedToolDto> ConfigureAsync(
        Guid toolId,
        ToolManagementRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Plan, cancellationToken);
        var tool = await data.ToolAsync(toolId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(tool, expectedVersion);
        }
        tool.ConfigureManagement(new ToolManagementData(
            request.LifeLimit,
            request.LifeUnit,
            request.LifeWarningPercent,
            request.IsTorqueTool,
            request.TorqueMinimumNewtonMetres,
            request.TorqueMaximumNewtonMetres,
            request.CalibrationIntervalDays));
        await Db.SaveChangesAsync(cancellationToken);
        return (await MapAsync([tool], cancellationToken))[0];
    }

    public async Task<ManagedToolDto> AssignAsync(
        Guid toolId,
        ToolAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Tools, cancellationToken);
        var tool = await data.ToolAsync(toolId, cancellationToken);
        var workCenterId = request.WorkCenterId;
        string placeDescription = "the tool crib";
        if (request.MachineId is { } machineId)
        {
            var machine = await Db.Machines
                .AsNoTracking()
                .Where(existing => existing.Id == machineId)
                .Select(existing => new { existing.Code, existing.WorkCenterId, existing.IsActive })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("machineId", "Machine not found.");
            if (!machine.IsActive)
            {
                throw new ValidationFailedException("machineId", $"Machine {machine.Code} is inactive.");
            }
            if (workCenterId is not null && workCenterId != machine.WorkCenterId)
            {
                throw new ValidationFailedException("workCenterId", $"Machine {machine.Code} is in another work center.");
            }
            workCenterId = machine.WorkCenterId;
            placeDescription = $"machine {machine.Code}";
        }
        else if (workCenterId is { } workCenterIdValue)
        {
            var workCenterCode = await Db.WorkCenters
                .AsNoTracking()
                .Where(workCenter => workCenter.Id == workCenterIdValue)
                .Select(workCenter => workCenter.Code)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("workCenterId", "Work center not found.");
            placeDescription = $"work center {workCenterCode}";
        }
        tool.Assign(request.MachineId, workCenterId, data.Now);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Tool),
            tool.Id.ToString(),
            $"Tool {tool.Code} assigned to {placeDescription}");
        await Db.SaveChangesAsync(cancellationToken);
        return (await MapAsync([tool], cancellationToken))[0];
    }

    public async Task<ManagedToolDto> ResetLifeAsync(
        Guid toolId,
        ResetToolLifeRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Tools, cancellationToken);
        var tool = await data.ToolAsync(toolId, cancellationToken);
        var usageBefore = tool.UsageCount;
        tool.ResetLife(request.IsRegrind);
        var action = request.IsRegrind ? "reground" : "life reset";
        var note = string.IsNullOrWhiteSpace(request.Note) ? "" : $" ({request.Note.Trim()})";
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Tool),
            tool.Id.ToString(),
            $"Tool {tool.Code} {action} after {usageBefore:0.##} {tool.LifeUnit ?? "uses"}{note}");
        await Db.SaveChangesAsync(cancellationToken);
        return (await MapAsync([tool], cancellationToken))[0];
    }

    public async Task<ToolValidationDto> ValidateAsync(string codeOrSerialNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Maintenance.Read, cancellationToken);
        var scannedValue = (codeOrSerialNumber ?? "").Trim();
        if (scannedValue.Length == 0)
        {
            throw new ValidationFailedException("code", "Scan or enter a tool code.");
        }
        var upperValue = scannedValue.ToUpperInvariant();
        var tool = await Db.Tools
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Code == upperValue || existing.SerialNumber == scannedValue, cancellationToken)
            ?? throw new NotFoundException("Tool", scannedValue);
        var problems = tool.UsageProblems(data.Today);
        return new ToolValidationDto(
            tool.Id,
            tool.Code,
            problems.Count == 0,
            problems,
            tool.IsTorqueTool,
            tool.TorqueMinimumNewtonMetres,
            tool.TorqueMaximumNewtonMetres);
    }

    private async Task<IReadOnlyList<ManagedToolDto>> MapAsync(IReadOnlyList<Tool> tools, CancellationToken cancellationToken)
    {
        var machineIds = tools
            .Where(tool => tool.AssignedMachineId is not null)
            .Select(tool => tool.AssignedMachineId!.Value)
            .Distinct()
            .ToList();
        var workCenterIds = tools
            .Where(tool => tool.AssignedWorkCenterId is not null)
            .Select(tool => tool.AssignedWorkCenterId!.Value)
            .Distinct()
            .ToList();
        var machineCodes = await Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var workCenterCodes = await Db.WorkCenters
            .AsNoTracking()
            .Where(workCenter => workCenterIds.Contains(workCenter.Id))
            .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken);
        var today = data.Today;
        var rows = new List<ManagedToolDto>();
        foreach (var tool in tools)
        {
            string? machineCode = null;
            if (tool.AssignedMachineId is { } machineId)
            {
                machineCode = machineCodes.GetValueOrDefault(machineId);
            }
            string? workCenterCode = null;
            if (tool.AssignedWorkCenterId is { } workCenterId)
            {
                workCenterCode = workCenterCodes.GetValueOrDefault(workCenterId);
            }
            rows.Add(new ManagedToolDto(
                tool.Id,
                tool.Code,
                tool.Name,
                tool.ToolType,
                tool.SerialNumber,
                tool.Status,
                tool.LifeLimit,
                tool.LifeUnit,
                tool.LifeWarningPercent,
                tool.UsageCount,
                tool.TotalUsageCount,
                tool.LifeRemaining,
                tool.LifeUsedPercent,
                tool.IsLifeWarning,
                tool.IsLifeExhausted,
                tool.RegrindCount,
                tool.LastUsedAtUtc,
                tool.IsTorqueTool,
                tool.TorqueMinimumNewtonMetres,
                tool.TorqueMaximumNewtonMetres,
                tool.CalibrationIntervalDays,
                tool.LastCalibratedOn,
                tool.LastCalibrationFailed,
                tool.CalibrationDueOn,
                tool.AssignedMachineId,
                machineCode,
                tool.AssignedWorkCenterId,
                workCenterCode,
                tool.UsageProblems(today),
                tool.Version));
        }
        return rows;
    }
}
