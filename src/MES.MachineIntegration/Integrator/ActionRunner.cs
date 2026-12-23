using MES.Application.Abstractions;
using MES.Domain.Common;
using MES.Domain.Machines;
using MES.MachineIntegration.Services;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MES.MachineIntegration.Integrator;

/// <summary>
/// Carries out one action of the Machine Integrator with the point values of its snapshot. An action either completes
/// or throws; it does not save anything itself (the processor saves the outcome), and it only adds database rows
/// after every check has passed, so a failed attempt leaves nothing behind.
/// </summary>
internal sealed class ActionRunner(
    MachineData data,
    AndonEscalator andonEscalator,
    IProcessLauncher processLauncher,
    IHostEnvironment hostEnvironment,
    IClock clock,
    IOptions<MachineIntegrationOptions> options)
{
    private static readonly SemaphoreSlim LogFileLock = new(1, 1);

    private IApplicationDbContext Db => data.Db;

    public async Task<string?> RunAsync(
        ActionExecution execution,
        ActionDefinition action,
        EdgeGateway gateway,
        CancellationToken cancellationToken)
    {
        var readings = ExecutionSnapshot.FromJson(execution.SnapshotJson);
        var actor = "integrator:" + execution.GroupCode;
        switch (action.Type)
        {
            case ActionType.LogToFile:
                return await LogToFileAsync(action, readings, cancellationToken);
            case ActionType.InvokeProcess:
                return await InvokeProcessAsync(action, gateway, readings, actor, cancellationToken);
            case ActionType.WriteTags:
                return await WriteTagsAsync(action, gateway, readings, actor, cancellationToken);
            case ActionType.RaiseAndon:
                return await RaiseAndonAsync(action, readings, actor, cancellationToken);
            default:
                throw new DomainException($"Action type {action.Type} is not supported.");
        }
    }

    // ---- log to file ----------------------------------------------------------------------------

    private async Task<string?> LogToFileAsync(
        ActionDefinition action,
        PointReadingSet readings,
        CancellationToken cancellationToken)
    {
        var parameters = ActionParameters.Read<LogToFileParameters>(action.ParametersJson);
        ActionParameters.ValidateLogFileName(parameters.FileName);
        var line = FormulaTemplate.Parse(parameters.Format).Expand(readings);

        var directory = Path.GetFullPath(
            Path.Combine(hostEnvironment.ContentRootPath, options.Value.Integrator.LogDirectory));
        Directory.CreateDirectory(directory);
        var path = Path.GetFullPath(Path.Combine(directory, parameters.FileName));
        // The file name was checked to be a plain name; this guards the folder boundary as well.
        if (!path.StartsWith(directory, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The log file must be inside the log folder.");
        }

        await LogFileLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(path, line + Environment.NewLine, cancellationToken);
        }
        finally
        {
            LogFileLock.Release();
        }
        return parameters.FileName;
    }

    // ---- invoke process -------------------------------------------------------------------------

    private async Task<string?> InvokeProcessAsync(
        ActionDefinition action,
        EdgeGateway gateway,
        PointReadingSet readings,
        string actor,
        CancellationToken cancellationToken)
    {
        if (!processLauncher.IsAvailable)
        {
            throw new DomainException("The process engine is not available in this host, so processes cannot be started.");
        }
        var parameters = ActionParameters.Read<InvokeProcessParameters>(action.ParametersJson);

        var inputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (inputName, inputTemplate) in parameters.Inputs ?? [])
        {
            inputs[inputName] = FormulaTemplate.Parse(inputTemplate ?? string.Empty).Expand(readings);
        }
        string? businessKey = null;
        if (!string.IsNullOrWhiteSpace(parameters.BusinessKeyTemplate))
        {
            businessKey = FormulaTemplate.Parse(parameters.BusinessKeyTemplate).Expand(readings);
        }
        var instanceNumber = await processLauncher.LaunchAsync(
            new ProcessLaunchRequest(
                parameters.ProcessCode,
                businessKey,
                gateway.PlantId,
                inputs,
                $"Machine Integrator action {action.Code} ({actor})"),
            cancellationToken);
        return "process instance " + instanceNumber;
    }

    // ---- write points ---------------------------------------------------------------------------

    private async Task<string?> WriteTagsAsync(
        ActionDefinition action,
        EdgeGateway gateway,
        PointReadingSet readings,
        string actor,
        CancellationToken cancellationToken)
    {
        var parameters = ActionParameters.Read<WriteTagsParameters>(action.ParametersJson);
        var connections = await data
            .ConnectionsWithDetails(tracking: false)
            .Where(machineConnection => machineConnection.EdgeGatewayId == gateway.Id)
            .ToListAsync(cancellationToken);
        var index = new PointIndex(connections);
        var now = clock.UtcNow;
        var reason = string.IsNullOrWhiteSpace(parameters.Reason) ? $"Action {action.Code}" : parameters.Reason.Trim();

        // First work out and check every value, then add the commands: all or nothing.
        var commands = new List<TagWriteCommand>();
        var events = new List<MachineEvent>();
        foreach (var assignment in parameters.Assignments)
        {
            var target = index.ByAlias(assignment.PointAlias)
                ?? throw new DomainException($"Point {assignment.PointAlias} does not exist on gateway {gateway.Code}.");
            if (!target.Tag.IsWritable)
            {
                throw new DomainException($"Point {target.Alias} is read-only.");
            }
            if (!target.Tag.IsEnabled || !target.Connection.IsEnabled)
            {
                throw new DomainException($"Point {target.Alias} or its connection is disabled.");
            }
            var value = ActionParameters.ParseFormula(assignment.ValueFormula, $"value of {target.Alias}")
                .EvaluateToText(readings);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new DomainException($"The formula for {target.Alias} gave no value.");
            }
            var isNumericType = target.Tag.DataType is not (TagDataType.String or TagDataType.Boolean);
            if (isNumericType && SignalProcessing.ParseNumber(value) is null)
            {
                throw new DomainException($"Point {target.Alias} needs a number, the formula gave '{value}'.");
            }
            commands.Add(new TagWriteCommand(
                gateway.Id,
                target.Connection.Id,
                target.Connection.MachineId,
                target.Tag.Id,
                value,
                reason,
                actor,
                now,
                TimeSpan.FromSeconds(options.Value.WriteCommandLifetimeSeconds)));
            events.Add(new MachineEvent(
                target.Connection.MachineId,
                target.Connection.Id,
                MachineEventKind.Integrator,
                $"{actor} requested to write '{value}' to {target.Tag.Code}: {reason}",
                now));
        }
        foreach (var command in commands)
        {
            Db.TagWriteCommands.Add(command);
        }
        foreach (var machineEvent in events)
        {
            Db.MachineEvents.Add(machineEvent);
        }
        return $"{commands.Count} value(s) queued for writing";
    }

    // ---- raise Andon ----------------------------------------------------------------------------

    private async Task<string?> RaiseAndonAsync(
        ActionDefinition action,
        PointReadingSet readings,
        string actor,
        CancellationToken cancellationToken)
    {
        var parameters = ActionParameters.Read<RaiseAndonParameters>(action.ParametersJson);
        var places = await data.MachinePlacesAsync([parameters.MachineId], cancellationToken);
        var place = places.GetValueOrDefault(parameters.MachineId)
            ?? throw new DomainException("The machine of the Andon action no longer exists.");
        var message = FormulaTemplate.Parse(parameters.MessageTemplate).Expand(readings);
        var now = clock.UtcNow;
        var number = await data.NextAndonNumberAsync(cancellationToken);
        var call = new AndonCall(
            number,
            new AndonLocation(place.PlantId, place.ProductionLineId, place.WorkCenterId, place.MachineId),
            parameters.Category,
            AndonSource.Integrator,
            $"Machine {place.Code}: {message}",
            actor,
            now);
        Db.AndonCalls.Add(call);
        var rules = await andonEscalator.ActiveRulesAsync(cancellationToken);
        await andonEscalator.EscalateAsync(call, rules, "machine " + place.Code, now, cancellationToken);
        return "Andon call " + number;
    }
}
