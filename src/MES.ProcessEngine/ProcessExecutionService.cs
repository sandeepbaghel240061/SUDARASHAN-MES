using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.ProcessEngine.Engine;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ProcessEngine;

public interface IProcessExecutionService
{
    Task<ProcessInstanceDto> StartAsync(StartProcessRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProcessInstanceDto>> InstancesAsync(InstanceFilter filter, CancellationToken cancellationToken = default);
    Task<ProcessInstanceDetailDto> InstanceAsync(Guid instanceId, CancellationToken cancellationToken = default);
    Task<ProcessInstanceDto> CancelAsync(Guid instanceId, CancelInstanceRequest request, CancellationToken cancellationToken = default);
    Task<ProcessInstanceDto> SuspendAsync(Guid instanceId, CancellationToken cancellationToken = default);
    /// <summary>Resumes a suspended instance or retries the failed step of a failed one.</summary>
    Task<ProcessInstanceDto> ResumeAsync(Guid instanceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProcessTaskDto>> TasksAsync(TaskFilter filter, CancellationToken cancellationToken = default);
    Task<ProcessTaskDto> DecideAsync(Guid taskId, DecideTaskRequest request, CancellationToken cancellationToken = default);
    Task<ProcessTaskDto> SubmitInputAsync(Guid taskId, SubmitInputRequest request, CancellationToken cancellationToken = default);

    Task<PublishEventResultDto> PublishEventAsync(PublishEventRequest request, CancellationToken cancellationToken = default);
    Task<ProcessDashboardDto> DashboardAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The runtime side of the workflow engine: start processes, follow instances (live and archived history), cancel,
/// suspend, resume and retry them, work the tasks assigned to one's role, publish events and monitor execution.
/// People complete tasks only when they hold the task's role (supervisors can complete any task); segregation of
/// duties of approvals is enforced by the task itself.
/// </summary>
internal sealed class ProcessExecutionService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ICurrentUser currentUser,
    IUserDirectory userDirectory,
    ProcessRuntime runtime,
    IProcessHistoryArchive historyArchive) : IProcessExecutionService
{
    private const int DefaultTake = 100;

    // ---- instances ------------------------------------------------------------------------------

    public async Task<ProcessInstanceDto> StartAsync(StartProcessRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Execute, cancellationToken);
        var definition = await runtime.DefinitionByCodeAsync(request.ProcessCode, cancellationToken)
            ?? throw new NotFoundException("Process", request.ProcessCode);
        var graph = (definition.ActiveVersion ?? throw new DomainException($"Process {definition.Code} has no released version.")).Graph();
        var inputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, text) in request.Inputs ?? [])
        {
            var declared = graph.Variables.FirstOrDefault(variable => string.Equals(variable.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? throw new ValidationFailedException("inputs", $"The process has no variable '{name}'.");
            if (!ProcessVariables.TryConvert(text, declared.Type, out var converted))
            {
                throw new ValidationFailedException("inputs", $"'{text}' is not a valid {declared.Type} for '{name}'.");
            }
            inputs[declared.Name] = converted;
        }
        var instance = await runtime.StartAsync(
            definition,
            inputs,
            request.BusinessKey,
            request.PlantId,
            null,
            null,
            guard.ActorName,
            0,
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(instance);
    }

    public async Task<IReadOnlyList<ProcessInstanceDto>> InstancesAsync(InstanceFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var query = dbContext.ProcessInstances.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.ProcessCode))
        {
            var code = filter.ProcessCode.Trim().ToUpperInvariant();
            query = query.Where(instance => instance.ProcessCode == code);
        }
        if (filter.Status is { } status)
        {
            query = query.Where(instance => instance.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.BusinessKey))
        {
            query = query.Where(instance => instance.BusinessKey == filter.BusinessKey);
        }
        if (filter.FromUtc is { } fromUtc)
        {
            query = query.Where(instance => instance.StartedAtUtc >= fromUtc);
        }
        var instances = await query
            .OrderByDescending(instance => instance.StartedAtUtc)
            .Take(filter.Take is > 0 and <= 500 ? filter.Take : DefaultTake)
            .ToListAsync(cancellationToken);
        return instances.Select(ToDto).ToList();
    }

    public async Task<ProcessInstanceDetailDto> InstanceAsync(Guid instanceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var instance = await dbContext.ProcessInstances.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == instanceId, cancellationToken)
            ?? throw new NotFoundException("Process instance", instanceId);
        var definition = await runtime.DefinitionAsync(instance.ProcessDefinitionId, cancellationToken);
        var graphJson = definition.GetVersion(instance.VersionNumber).GraphJson;

        var steps = await dbContext.ProcessStepRecords.AsNoTracking()
            .Where(step => step.ProcessInstanceId == instanceId)
            .OrderBy(step => step.Sequence)
            .ToListAsync(cancellationToken);
        var stepDtos = steps.Select(step => new ProcessStepDto(
            step.Sequence,
            step.NodeId,
            step.NodeName,
            step.ActivityType,
            step.Outcome.ToString(),
            step.OutcomeName,
            step.Message,
            step.Attempt,
            step.StartedAtUtc,
            step.FinishedAtUtc,
            step.Actor)).ToList();
        var fromArchive = false;
        if (historyArchive.IsConfigured && instance.TenantId != Guid.Empty)
        {
            var archived = await historyArchive.StepsAsync(instance.TenantId, instanceId, cancellationToken);
            if (archived.Count > 0)
            {
                fromArchive = true;
                var liveSequences = stepDtos.Select(step => step.Sequence).ToHashSet();
                stepDtos.AddRange(archived
                    .Where(step => !liveSequences.Contains(step.Sequence))
                    .Select(step => new ProcessStepDto(
                        step.Sequence,
                        step.NodeId,
                        step.NodeName,
                        step.ActivityType,
                        step.Outcome,
                        step.OutcomeName,
                        step.Message,
                        step.Attempt,
                        step.StartedAtUtc,
                        step.FinishedAtUtc,
                        step.Actor)));
                stepDtos = stepDtos.OrderBy(step => step.Sequence).ToList();
            }
        }
        var tasks = await dbContext.ProcessTasks.AsNoTracking()
            .Where(task => task.ProcessInstanceId == instanceId)
            .OrderBy(task => task.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return new ProcessInstanceDetailDto(
            ToDto(instance),
            graphJson,
            instance.VariablesJson,
            stepDtos,
            tasks.Select(task => ToDto(task, clock.UtcNow)).ToList(),
            fromArchive);
    }

    public async Task<ProcessInstanceDto> CancelAsync(Guid instanceId, CancelInstanceRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Supervise, cancellationToken);
        var instance = await LoadInstanceAsync(instanceId, cancellationToken);
        instance.Cancel(request.Reason, clock.UtcNow, guard.ActorName);
        var openTasks = await dbContext.ProcessTasks
            .Where(task => task.ProcessInstanceId == instanceId && task.Status == ProcessTaskStatus.Open)
            .ToListAsync(cancellationToken);
        foreach (var task in openTasks)
        {
            task.Cancel(clock.UtcNow, guard.ActorName);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProcessInstance),
            instance.Id.ToString(),
            $"Process instance {instance.Number} cancelled: {request.Reason}");
        // A parent waiting for this subprocess continues on its failure path.
        if (instance.ParentTaskId is { } parentTaskId)
        {
            var parentTask = await dbContext.ProcessTasks.FirstOrDefaultAsync(task => task.Id == parentTaskId, cancellationToken);
            if (parentTask is { Status: ProcessTaskStatus.Open })
            {
                parentTask.CompleteBySystem("failed", null, clock.UtcNow, guard.ActorName);
                await runtime.ResumeAfterTaskAsync(parentTask, null, guard.ActorName, 0, cancellationToken);
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(instance);
    }

    public async Task<ProcessInstanceDto> SuspendAsync(Guid instanceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Supervise, cancellationToken);
        var instance = await LoadInstanceAsync(instanceId, cancellationToken);
        instance.Suspend(clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessInstance), instance.Id.ToString(), $"Process instance {instance.Number} suspended");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(instance);
    }

    public async Task<ProcessInstanceDto> ResumeAsync(Guid instanceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Supervise, cancellationToken);
        var instance = await LoadInstanceAsync(instanceId, cancellationToken);
        instance.Reactivate(clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessInstance), instance.Id.ToString(), $"Process instance {instance.Number} resumed");
        await runtime.RunAsync(instance, guard.ActorName, null, 0, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(instance);
    }

    // ---- tasks ----------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ProcessTaskDto>> TasksAsync(TaskFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var query = dbContext.ProcessTasks.AsNoTracking().AsQueryable();
        query = query.Where(task => task.Status == (filter.Status ?? ProcessTaskStatus.Open));
        if (filter.Kind is { } kind)
        {
            query = query.Where(task => task.Kind == kind);
        }
        else if (filter.ProcessInstanceId is null)
        {
            // Without a filter the task list shows the tasks for people, not timers and event waits.
            query = query.Where(task => task.Kind == ProcessTaskKind.Approval || task.Kind == ProcessTaskKind.Input);
        }
        if (filter.ProcessInstanceId is { } instanceId)
        {
            query = query.Where(task => task.ProcessInstanceId == instanceId);
        }
        if (filter.MineOnly)
        {
            var myRoles = await RolesOfCurrentUserAsync(cancellationToken);
            query = query.Where(task => task.AssignedRole != null && myRoles.Contains(task.AssignedRole));
        }
        var tasks = await query
            .OrderBy(task => task.DueAtUtc == null)
            .ThenBy(task => task.DueAtUtc)
            .ThenBy(task => task.CreatedAtUtc)
            .Take(filter.Take is > 0 and <= 500 ? filter.Take : DefaultTake)
            .ToListAsync(cancellationToken);
        return tasks.Select(task => ToDto(task, clock.UtcNow)).ToList();
    }

    public async Task<ProcessTaskDto> DecideAsync(Guid taskId, DecideTaskRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Execute, cancellationToken);
        var task = await LoadTaskAsync(taskId, cancellationToken);
        await EnsureMayCompleteAsync(task, cancellationToken);
        task.Decide(request.Approve, request.Comment, clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProcessTask),
            task.Id.ToString(),
            $"Task '{task.Title}' of {task.InstanceNumber} {(request.Approve ? "approved" : "rejected")}" + (request.Comment is null ? "" : $": {request.Comment}"));
        await runtime.ResumeAfterTaskAsync(task, null, guard.ActorName, 0, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(task, clock.UtcNow);
    }

    public async Task<ProcessTaskDto> SubmitInputAsync(Guid taskId, SubmitInputRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Execute, cancellationToken);
        var task = await LoadTaskAsync(taskId, cancellationToken);
        await EnsureMayCompleteAsync(task, cancellationToken);
        task.SubmitInput(request.Value, request.Comment, clock.UtcNow, guard.ActorName);
        await runtime.ResumeAfterTaskAsync(task, null, guard.ActorName, 0, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(task, clock.UtcNow);
    }

    private async Task EnsureMayCompleteAsync(ProcessTask task, CancellationToken cancellationToken)
    {
        if (await guard.HasAsync(Permissions.Process.Supervise, cancellationToken))
        {
            return;
        }
        var myRoles = await RolesOfCurrentUserAsync(cancellationToken);
        if (task.AssignedRole is null || !myRoles.Contains(task.AssignedRole))
        {
            throw new ForbiddenException($"role {task.AssignedRole}");
        }
    }

    /// <summary>The roles the signed-in user holds, from the role directory.</summary>
    private async Task<List<string>> RolesOfCurrentUserAsync(CancellationToken cancellationToken)
    {
        var roles = new List<string>();
        var userId = currentUser.UserId;
        foreach (var roleName in await userDirectory.RoleNamesAsync(cancellationToken))
        {
            var members = await userDirectory.ActiveUsersInRoleAsync(roleName, cancellationToken);
            if (members.Any(member => member.UserId == userId))
            {
                roles.Add(roleName);
            }
        }
        return roles;
    }

    // ---- events and dashboard -------------------------------------------------------------------

    public async Task<PublishEventResultDto> PublishEventAsync(PublishEventRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Execute, cancellationToken);
        var data = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in request.Data ?? [])
        {
            data[key] = value;
        }
        var affected = await runtime.PublishEventAsync(request.EventName, request.CorrelationKey, data, cancellationToken);
        audit.Record(
            AuditAction.BusinessEvent,
            "ProcessEvent",
            request.EventName,
            $"Event {request.EventName} published ({affected} instance(s) affected)");
        await dbContext.SaveChangesAsync(cancellationToken);
        return new PublishEventResultDto(affected);
    }

    public async Task<ProcessDashboardDto> DashboardAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var now = clock.UtcNow;
        var todayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var counts = await dbContext.ProcessInstances.AsNoTracking()
            .GroupBy(instance => instance.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        int CountOf(ProcessInstanceStatus status) => counts.FirstOrDefault(entry => entry.Status == status)?.Count ?? 0;
        var completedToday = await dbContext.ProcessInstances.AsNoTracking()
            .CountAsync(instance => instance.Status == ProcessInstanceStatus.Completed && instance.FinishedAtUtc >= todayStart, cancellationToken);
        var openTasks = await dbContext.ProcessTasks.AsNoTracking()
            .CountAsync(task => task.Status == ProcessTaskStatus.Open && (task.Kind == ProcessTaskKind.Approval || task.Kind == ProcessTaskKind.Input), cancellationToken);
        var overdueTasks = await dbContext.ProcessTasks.AsNoTracking()
            .CountAsync(task => task.Status == ProcessTaskStatus.Open && (task.Kind == ProcessTaskKind.Approval || task.Kind == ProcessTaskKind.Input) && task.DueAtUtc < now, cancellationToken);
        var failures = await dbContext.ProcessInstances.AsNoTracking()
            .Where(instance => instance.Status == ProcessInstanceStatus.Failed)
            .OrderByDescending(instance => instance.LastActivityAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);
        return new ProcessDashboardDto(
            CountOf(ProcessInstanceStatus.Running),
            CountOf(ProcessInstanceStatus.Waiting),
            CountOf(ProcessInstanceStatus.Failed),
            CountOf(ProcessInstanceStatus.Suspended),
            completedToday,
            openTasks,
            overdueTasks,
            failures.Select(ToDto).ToList());
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<ProcessInstance> LoadInstanceAsync(Guid instanceId, CancellationToken cancellationToken)
    {
        return await dbContext.ProcessInstances.FirstOrDefaultAsync(instance => instance.Id == instanceId, cancellationToken)
            ?? throw new NotFoundException("Process instance", instanceId);
    }

    private async Task<ProcessTask> LoadTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        return await dbContext.ProcessTasks.FirstOrDefaultAsync(task => task.Id == taskId, cancellationToken)
            ?? throw new NotFoundException("Task", taskId);
    }

    internal static ProcessInstanceDto ToDto(ProcessInstance instance)
    {
        var waitingNodes = instance.State().Tokens
            .Where(token => token.WaitingTaskId is not null)
            .Select(token => token.NodeId)
            .Distinct()
            .ToList();
        return new ProcessInstanceDto(
            instance.Id,
            instance.Number,
            instance.ProcessCode,
            instance.ProcessName,
            instance.VersionNumber,
            instance.Status,
            instance.BusinessKey,
            instance.PlantId,
            instance.ParentInstanceId,
            instance.StartedBy,
            instance.StartedAtUtc,
            instance.LastActivityAtUtc,
            instance.FinishedAtUtc,
            instance.ErrorMessage,
            instance.FailedNodeId,
            instance.StepCount,
            waitingNodes);
    }

    internal static ProcessTaskDto ToDto(ProcessTask task, DateTimeOffset now)
    {
        return new ProcessTaskDto(
            task.Id,
            task.ProcessInstanceId,
            task.InstanceNumber,
            task.NodeId,
            task.Kind,
            task.Status,
            task.Title,
            task.Instructions,
            task.AssignedRole,
            task.InputVariable,
            task.InputPattern,
            task.DueAtUtc,
            task.IsOverdue(now),
            task.CreatedAtUtc,
            task.EventName,
            task.CorrelationKey,
            task.Outcome,
            task.ResultValue,
            task.Comment,
            task.CompletedBy,
            task.CompletedAtUtc);
    }
}
