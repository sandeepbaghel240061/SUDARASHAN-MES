using MES.Domain.Quality;

namespace MES.Application.Abstractions;

/// <summary>
/// Where the business rules are asked. Each module that executes an action asks the rules of the trigger point
/// before it changes anything. The rule engine documents the facts each trigger point offers.
/// </summary>
public static class RuleTriggerPoints
{
    /// <summary>Before an operation starts (production execution).</summary>
    public const string OperationStart = "production.operation.start";
    /// <summary>Before good, scrap or rework is reported on an operation.</summary>
    public const string ProductionReport = "production.operation.report";
    /// <summary>Before an operation is completed.</summary>
    public const string OperationComplete = "production.operation.complete";
    /// <summary>Before material of a lot or serial number is issued to a production order.</summary>
    public const string MaterialConsumption = "inventory.material.consume";
    /// <summary>When a process step asks the rules (rule evaluation activity), with the process variables as facts.</summary>
    public const string Process = "process.evaluate";

    public static IReadOnlyList<string> All { get; } =
    [
        OperationStart,
        ProductionReport,
        OperationComplete,
        MaterialConsumption,
        Process,
    ];
}

/// <summary>
/// What an action at a trigger point is about. The rule engine loads the standard facts of these records (machine
/// status, lot status and expiry, order, operation, operator, material, product) and adds <see cref="ExtraFacts"/>.
/// </summary>
public sealed record RuleSubject(
    string TriggerPoint,
    Guid? PlantId,
    Guid? ProductionOrderId = null,
    Guid? OrderOperationId = null,
    Guid? MachineId = null,
    Guid? OperatorId = null,
    Guid? MaterialId = null,
    Guid? MaterialLotId = null,
    IReadOnlyDictionary<string, object?>? ExtraFacts = null,
    string? EntityType = null,
    string? EntityReference = null);

/// <summary>A rule that matched and what it did.</summary>
public sealed record RuleOutcome(string RuleCode, string RuleName, string Action, string Message, string? Result);

/// <summary>The result of asking the rules of a trigger point.</summary>
public sealed record RuleGateResult(IReadOnlyList<RuleOutcome> Blocks, IReadOnlyList<RuleOutcome> Others)
{
    public static RuleGateResult Nothing { get; } = new([], []);

    public bool IsBlocked => Blocks.Count > 0;
}

/// <summary>
/// The business rule engine as seen by the modules. <see cref="EnforceAsync"/> evaluates the active rules of the
/// trigger point: a matching Block rule refuses the action (a <c>DomainException</c> with the rule messages; the
/// refusal is logged separately so it survives the rollback), the other actions (warning, nonconformance, process
/// start, notification) are added to the caller's unit of work and saved with the action. Without the rule engine
/// nothing is checked.
/// </summary>
public interface IBusinessRuleGate
{
    Task<RuleGateResult> EnforceAsync(RuleSubject subject, CancellationToken cancellationToken = default);

    /// <summary>Evaluates without enforcing or acting (for the process rule activity and previews).</summary>
    Task<RuleGateResult> EvaluateAsync(RuleSubject subject, CancellationToken cancellationToken = default);
}

internal sealed class NoBusinessRuleGate : IBusinessRuleGate
{
    public Task<RuleGateResult> EnforceAsync(RuleSubject subject, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(RuleGateResult.Nothing);
    }

    public Task<RuleGateResult> EvaluateAsync(RuleSubject subject, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(RuleGateResult.Nothing);
    }
}

/// <summary>A request to start a process from another module (for example a business rule).</summary>
public sealed record ProcessLaunchRequest(
    string ProcessCode,
    string? BusinessKey,
    Guid? PlantId,
    IReadOnlyDictionary<string, object?> Inputs,
    string Reason);

/// <summary>
/// Starts processes and delivers events to them. The workflow engine implements it: <see cref="LaunchAsync"/>
/// starts the active version of a process and runs it until it waits (in the caller's unit of work);
/// <see cref="PublishEventAsync"/> resumes instances waiting for the event and starts processes with an event
/// trigger. Without the workflow engine nothing happens.
/// </summary>
public interface IProcessLauncher
{
    bool IsAvailable { get; }

    /// <summary>Returns the new instance number.</summary>
    Task<string> LaunchAsync(ProcessLaunchRequest request, CancellationToken cancellationToken = default);

    /// <summary>Returns how many instances were resumed or started.</summary>
    Task<int> PublishEventAsync(
        string eventName,
        string? correlationKey,
        IReadOnlyDictionary<string, object?> data,
        CancellationToken cancellationToken = default);
}

internal sealed class NoProcessLauncher : IProcessLauncher
{
    public bool IsAvailable => false;

    public Task<string> LaunchAsync(ProcessLaunchRequest request, CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("The workflow engine is not installed.");
    }

    public Task<int> PublishEventAsync(
        string eventName,
        string? correlationKey,
        IReadOnlyDictionary<string, object?> data,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(0);
    }
}

/// <summary>A deviation found by a rule or a process.</summary>
public sealed record DeviationReport(
    string Title,
    string? Description,
    DefectSeverity Severity,
    Guid? PlantId,
    Guid? MaterialId,
    Guid? MaterialLotId,
    Guid? ProductionOrderId,
    Guid? OrderOperationId,
    decimal? AffectedQuantity);

/// <summary>
/// Opens quality nonconformances for rules and processes. The quality module implements it; the nonconformance is
/// added to the caller's unit of work. Without the quality module nothing is opened.
/// </summary>
public interface IDeviationReporter
{
    bool IsAvailable { get; }

    /// <summary>Returns the nonconformance number.</summary>
    Task<string?> ReportAsync(DeviationReport report, CancellationToken cancellationToken = default);
}

internal sealed class NoDeviationReporter : IDeviationReporter
{
    public bool IsAvailable => false;

    public Task<string?> ReportAsync(DeviationReport report, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }
}

/// <summary>A process step record as it is kept in the historical database.</summary>
public sealed record ArchivedProcessStep(
    Guid Id,
    Guid TenantId,
    Guid ProcessInstanceId,
    string InstanceNumber,
    string ProcessCode,
    int Sequence,
    string NodeId,
    string NodeName,
    string ActivityType,
    string Outcome,
    string? OutcomeName,
    string? Message,
    int Attempt,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset FinishedAtUtc,
    string Actor);

/// <summary>A rule evaluation record as it is kept in the historical database.</summary>
public sealed record ArchivedRuleEvaluation(
    Guid Id,
    Guid TenantId,
    Guid BusinessRuleId,
    string RuleCode,
    int RuleRevision,
    string TriggerPoint,
    string Action,
    string? EntityType,
    string? EntityReference,
    string Message,
    string FactsJson,
    string? Result,
    DateTimeOffset EvaluatedAtUtc,
    string Actor);

/// <summary>
/// Process and rule history in the historical database (ODS, connection string "MesArchive"). The live production
/// database (PDS) keeps running instances and recent history; the step history of finished instances and old rule
/// evaluations move here. Without a historical database the live database keeps every record.
/// </summary>
public interface IProcessHistoryArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the records; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveStepsAsync(IReadOnlyList<ArchivedProcessStep> steps, CancellationToken cancellationToken = default);

    Task ArchiveRuleEvaluationsAsync(IReadOnlyList<ArchivedRuleEvaluation> evaluations, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedProcessStep>> StepsAsync(
        Guid tenantId,
        Guid processInstanceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedRuleEvaluation>> RuleEvaluationsAsync(
        Guid tenantId,
        string? ruleCode,
        DateTimeOffset? fromUtc,
        int maximumRows,
        CancellationToken cancellationToken = default);
}

/// <summary>A row of a custom table moved to the historical database.</summary>
public sealed record ArchivedCustomRow(
    Guid Id,
    Guid TenantId,
    Guid CustomTableId,
    string TableCode,
    string DataJson,
    DateTimeOffset CreatedAtUtc,
    string? CreatedBy);

/// <summary>
/// Old rows of custom tables in the historical database (ODS). The live database (PDS) keeps the working rows; a
/// developer archives rows that are no longer needed for daily work and reads them back for history and reports.
/// </summary>
public interface ICustomDataArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the rows; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveRowsAsync(IReadOnlyList<ArchivedCustomRow> rows, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedCustomRow>> RowsAsync(
        Guid tenantId,
        string tableCode,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
}
