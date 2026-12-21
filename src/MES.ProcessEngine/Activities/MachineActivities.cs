using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.MachineIntegration.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MES.ProcessEngine.Activities;

/// <summary>Finds a machine tag by machine code and tag code and reads its live value.</summary>
internal static class MachineTagAccess
{
    public sealed record ResolvedTag(MachineTag Tag, Guid MachineId);

    public static async Task<ResolvedTag?> ResolveAsync(
        IApplicationDbContext dbContext,
        string machineCode,
        string tagCode,
        CancellationToken cancellationToken)
    {
        var machine = await dbContext.Machines.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Code == machineCode.ToUpper(), cancellationToken);
        if (machine is null)
        {
            return null;
        }
        var connections = await dbContext.MachineConnections
            .AsNoTracking()
            .Include(connection => connection.Tags)
            .Where(connection => connection.MachineId == machine.Id)
            .ToListAsync(cancellationToken);
        var tag = connections
            .SelectMany(connection => connection.Tags)
            .FirstOrDefault(candidate => string.Equals(candidate.Code, tagCode, StringComparison.OrdinalIgnoreCase));
        return tag is null ? null : new ResolvedTag(tag, machine.Id);
    }

    public static async Task<object?> ReadAsync(
        IApplicationDbContext dbContext,
        MachineTag tag,
        CancellationToken cancellationToken)
    {
        var snapshot = await dbContext.TagSnapshots.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == tag.Id, cancellationToken);
        if (snapshot is null || snapshot.Quality != TagQuality.Good)
        {
            return null;
        }
        return snapshot.NumericValue is { } number ? number : snapshot.Value;
    }
}

/// <summary>Reads or writes one machine tag.</summary>
internal sealed class PlcCommunicationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.PlcCommunication,
        "PLC communication",
        ActivityCategories.Machines,
        "Reads the live value of a machine tag into a variable, or writes a value to a writable tag (supervised write: needs the permission to operate machines, a reason is recorded, the edge gateway carries it out). The MES never replaces safety logic. Simulations read the value given by the tester and write nothing.",
        "cpu",
        [
            new ActivitySettingInfo("mode", "Mode", ActivitySettingKind.Choice, true, null, ["read", "write"], "read"),
            new ActivitySettingInfo("machineExpression", "Machine code", ActivitySettingKind.Expression, true, "For example: \"CNC-01\""),
            new ActivitySettingInfo("tagExpression", "Tag code", ActivitySettingKind.Expression, true, "For example: \"SPINDLE_LOAD\""),
            new ActivitySettingInfo("variable", "Store the value in variable (read)", ActivitySettingKind.Variable),
            new ActivitySettingInfo("valueExpression", "Value to write (write)", ActivitySettingKind.Expression),
            new ActivitySettingInfo("reason", "Reason (write)", ActivitySettingKind.Template, false, "Recorded in the audit trail", DefaultValue: "Process {{process.code}}"),
        ],
        ["ok", "nok"]);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        var mode = node.Setting("mode") ?? "read";
        if (mode == "read" && node.Setting("variable") is null)
        {
            yield return "A read needs a variable to store the value in.";
        }
        if (mode == "write" && node.Setting("valueExpression") is null)
        {
            yield return "A write needs the value to write.";
        }
    }

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var machineCode = ExpressionValues.AsText(context.EvaluateSetting("machineExpression"));
        var tagCode = ExpressionValues.AsText(context.EvaluateSetting("tagExpression"));
        var isWrite = (context.Setting("mode") ?? "read") == "write";
        if (context.IsSimulation)
        {
            if (!isWrite)
            {
                var simulated = context.SimulatedValue();
                context.SetVariable(context.RequiredSetting("variable"), simulated);
                return ActivityResult.Next("ok", $"simulation: {machineCode}.{tagCode} = {simulated ?? "(no value given)"}");
            }
            return ActivityResult.Next("ok", $"simulation: would write to {machineCode}.{tagCode}");
        }
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var resolved = await MachineTagAccess.ResolveAsync(dbContext, machineCode, tagCode, cancellationToken);
        if (resolved is null)
        {
            return ActivityResult.Next("nok", $"Tag {tagCode} of machine {machineCode} does not exist.");
        }
        if (!isWrite)
        {
            var value = await MachineTagAccess.ReadAsync(dbContext, resolved.Tag, cancellationToken);
            if (value is null)
            {
                return ActivityResult.Next("nok", $"{machineCode}.{tagCode} has no good value.");
            }
            context.SetVariable(context.RequiredSetting("variable"), value);
            return ActivityResult.Next("ok", $"{machineCode}.{tagCode} = {ExpressionValues.AsText(value)}");
        }
        var machineMonitoring = context.Services.GetRequiredService<IMachineMonitoringService>();
        var valueToWrite = ExpressionValues.AsText(context.EvaluateSetting("valueExpression"));
        var reason = context.Setting("reason") is { } reasonTemplate ? context.Render(reasonTemplate) : $"Process {context.ProcessCode} {context.InstanceNumber}";
        await machineMonitoring.WriteTagAsync(resolved.Tag.Id, new WriteTagRequest(valueToWrite, reason), cancellationToken);
        return ActivityResult.Next("ok", $"write of '{valueToWrite}' to {machineCode}.{tagCode} requested");
    }
}

/// <summary>Sends a command to a machine by writing a command tag. Same safeguards as a tag write.</summary>
internal sealed class MachineOperationActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.MachineOperation,
        "Machine operation",
        ActivityCategories.Machines,
        "Sends a command (for example start, program select, release) by writing a value to the machine's command tag. The write is supervised and audited. The MES never bypasses machine safety systems. Simulations write nothing.",
        "play-circle",
        [
            new ActivitySettingInfo("machineExpression", "Machine code", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("commandTagExpression", "Command tag code", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("commandValueExpression", "Command value", ActivitySettingKind.Expression, true, "For example: 1 or \"START\""),
            new ActivitySettingInfo("reason", "Reason", ActivitySettingKind.Template, false, "Recorded in the audit trail"),
        ],
        ["ok", "nok"]);

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var machineCode = ExpressionValues.AsText(context.EvaluateSetting("machineExpression"));
        var tagCode = ExpressionValues.AsText(context.EvaluateSetting("commandTagExpression"));
        var commandValue = ExpressionValues.AsText(context.EvaluateSetting("commandValueExpression"));
        if (context.IsSimulation)
        {
            return ActivityResult.Next("ok", $"simulation: would send '{commandValue}' to {machineCode}.{tagCode}");
        }
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var resolved = await MachineTagAccess.ResolveAsync(dbContext, machineCode, tagCode, cancellationToken);
        if (resolved is null)
        {
            return ActivityResult.Next("nok", $"Tag {tagCode} of machine {machineCode} does not exist.");
        }
        var reason = context.Setting("reason") is { } reasonTemplate ? context.Render(reasonTemplate) : $"Process {context.ProcessCode} {context.InstanceNumber}";
        var machineMonitoring = context.Services.GetRequiredService<IMachineMonitoringService>();
        await machineMonitoring.WriteTagAsync(resolved.Tag.Id, new WriteTagRequest(commandValue, reason), cancellationToken);
        return ActivityResult.Next("ok", $"command '{commandValue}' sent to {machineCode}.{tagCode}");
    }
}

/// <summary>Waits until a machine acknowledge signal has the expected value (handshake), with a time limit.</summary>
internal sealed class MachineHandshakeActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.MachineHandshake,
        "Machine handshake",
        ActivityCategories.Machines,
        "Optionally writes a request value, then checks the acknowledge tag until it has the expected value (checked every few seconds) or the time limit passes. Outcome 'acknowledged' or 'timeout'. Simulations take the acknowledge value from the tester.",
        "handshake",
        [
            new ActivitySettingInfo("machineExpression", "Machine code", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("requestTagExpression", "Request tag code", ActivitySettingKind.Expression, false, "Written once before waiting"),
            new ActivitySettingInfo("requestValueExpression", "Request value", ActivitySettingKind.Expression),
            new ActivitySettingInfo("acknowledgeTagExpression", "Acknowledge tag code", ActivitySettingKind.Expression, true),
            new ActivitySettingInfo("expectedValueExpression", "Expected value", ActivitySettingKind.Expression, true, "For example: 1"),
            new ActivitySettingInfo("timeoutSeconds", "Time limit (seconds)", ActivitySettingKind.Number, false, "Default 60", DefaultValue: "60"),
            new ActivitySettingInfo("pollSeconds", "Check every (seconds)", ActivitySettingKind.Number, false, "Default 5", DefaultValue: "5"),
        ],
        ["acknowledged", "timeout"]);

    private const string StartedAtVariable = "process.handshakeStartedAt";

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var machineCode = ExpressionValues.AsText(context.EvaluateSetting("machineExpression"));
        var acknowledgeTag = ExpressionValues.AsText(context.EvaluateSetting("acknowledgeTagExpression"));
        var expectedValue = context.EvaluateSetting("expectedValueExpression");
        var timeoutSeconds = context.NumberSetting("timeoutSeconds") ?? 60;
        var pollSeconds = Math.Max(1, context.NumberSetting("pollSeconds") ?? 5);
        var stateName = $"{StartedAtVariable}.{context.Node.Id}";
        if (context.IsSimulation)
        {
            var simulated = context.SimulatedValue();
            var simulatedMatches = simulated is not null && ExpressionValues.AreEqual(ExpressionValues.Normalize(simulated), expectedValue);
            return ActivityResult.Next(simulatedMatches ? "acknowledged" : "timeout", $"simulation: acknowledge value {simulated ?? "(none)"}");
        }
        var dbContext = context.Services.GetRequiredService<IApplicationDbContext>();
        var firstRun = context.Variables[stateName] is null;
        if (firstRun)
        {
            context.Variables.Set(stateName, context.Now);
            if (context.EvaluateSetting("requestTagExpression") is { } requestTagValue)
            {
                var requestTag = ExpressionValues.AsText(requestTagValue);
                var resolvedRequest = await MachineTagAccess.ResolveAsync(dbContext, machineCode, requestTag, cancellationToken);
                if (resolvedRequest is null)
                {
                    return ActivityResult.Fail($"Tag {requestTag} of machine {machineCode} does not exist.");
                }
                var requestValue = ExpressionValues.AsText(context.EvaluateSetting("requestValueExpression"));
                var machineMonitoring = context.Services.GetRequiredService<IMachineMonitoringService>();
                await machineMonitoring.WriteTagAsync(
                    resolvedRequest.Tag.Id,
                    new WriteTagRequest(requestValue, $"Handshake in process {context.ProcessCode} {context.InstanceNumber}"),
                    cancellationToken);
            }
        }
        var resolved = await MachineTagAccess.ResolveAsync(dbContext, machineCode, acknowledgeTag, cancellationToken);
        if (resolved is null)
        {
            return ActivityResult.Fail($"Tag {acknowledgeTag} of machine {machineCode} does not exist.");
        }
        var currentValue = await MachineTagAccess.ReadAsync(dbContext, resolved.Tag, cancellationToken);
        if (currentValue is not null && ExpressionValues.AreEqual(ExpressionValues.Normalize(currentValue), expectedValue))
        {
            context.Variables.Set(stateName, null);
            return ActivityResult.Next("acknowledged", $"{machineCode}.{acknowledgeTag} acknowledged");
        }
        var startedAt = ExpressionValues.TryDate(context.Variables[stateName], out var startedAtDate) ? startedAtDate : context.Now;
        if (context.Now >= startedAt.AddSeconds((double)timeoutSeconds))
        {
            context.Variables.Set(stateName, null);
            return ActivityResult.Next("timeout", $"no acknowledge from {machineCode}.{acknowledgeTag} within {timeoutSeconds:0.##} s");
        }
        return ActivityResult.CheckAgainAt(context.Now.AddSeconds((double)pollSeconds), $"Handshake {machineCode}", "waiting for the machine acknowledge");
    }
}
