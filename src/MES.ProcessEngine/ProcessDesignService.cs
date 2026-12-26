using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.ProcessEngine.Activities;
using MES.ProcessEngine.Engine;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ProcessEngine;

public interface IProcessDesignService
{
    Task<IReadOnlyList<ActivityDescriptorDto>> ActivitiesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExpressionFunctionDto>> FunctionsAsync(CancellationToken cancellationToken = default);
    Task<ExpressionCheckDto> CheckExpressionAsync(ExpressionCheckRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProcessDefinitionDto>> ListAsync(ProcessDefinitionFilter filter, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> GetAsync(string processCode, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> CreateAsync(CreateProcessRequest request, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> UpdateAsync(string processCode, UpdateProcessRequest request, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> SetActiveAsync(string processCode, bool isActive, CancellationToken cancellationToken = default);

    Task<ProcessGraphDto> GetGraphAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default);
    Task<ProcessGraphDto> SaveGraphAsync(string processCode, SaveGraphRequest request, CancellationToken cancellationToken = default);
    Task<ValidationResultDto> ValidateAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default);
    Task<ValidationResultDto> ValidateGraphJsonAsync(string graphJson, CancellationToken cancellationToken = default);

    Task<ProcessDefinitionDto> CreateDraftAsync(string processCode, CreateDraftRequest request, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> DiscardDraftAsync(string processCode, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> ReleaseAsync(string processCode, int versionNumber, ReleaseRequest request, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> RollbackAsync(string processCode, int versionNumber, RollbackRequest request, CancellationToken cancellationToken = default);
    Task<ProcessDefinitionDto> RetireAsync(string processCode, int versionNumber, CancellationToken cancellationToken = default);

    Task<SimulationResultDto> SimulateAsync(SimulateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Runs the saved test cases of a design (given as JSON, so unsaved changes can be tested).</summary>
    Task<ProcessTestRunDto> RunTestsAsync(string graphJson, CancellationToken cancellationToken = default);

    /// <summary>Runs the saved test cases of a stored version (default: the draft, else the active version).</summary>
    Task<ProcessTestRunDto> RunTestsAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProcessTriggerDto>> TriggersAsync(string processCode, CancellationToken cancellationToken = default);
    Task<ProcessTriggerDto> AddTriggerAsync(string processCode, TriggerRequest request, CancellationToken cancellationToken = default);
    Task<ProcessTriggerDto> UpdateTriggerAsync(Guid triggerId, TriggerRequest request, CancellationToken cancellationToken = default);
    Task<ProcessTriggerDto> SetTriggerActiveAsync(Guid triggerId, bool isActive, CancellationToken cancellationToken = default);
}

/// <summary>
/// The design side of the workflow engine, used by the standalone Process Builder: process definitions with
/// versions (draft, release, rollback, retire), the design graph with validation, the activity library, the
/// expression checker, triggers, and simulation / debugging. Releasing needs a second person (the last editor cannot
/// release) and a valid design.
/// </summary>
internal sealed class ProcessDesignService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ActivityLibrary library,
    IServiceProvider services) : IProcessDesignService
{
    // ---- catalogs -------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ActivityDescriptorDto>> ActivitiesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        return library.Descriptors.Select(ProcessMapping.ToDto).ToList();
    }

    public async Task<IReadOnlyList<ExpressionFunctionDto>> FunctionsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        return ExpressionFunctions.All
            .Select(function => new ExpressionFunctionDto(function.Name, function.Usage, function.Description))
            .ToList();
    }

    public async Task<ExpressionCheckDto> CheckExpressionAsync(ExpressionCheckRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        try
        {
            var expression = ExpressionParser.Parse(request.Expression);
            return new ExpressionCheckDto(true, null, ExpressionParser.VariablesOf(expression));
        }
        catch (DomainException exception)
        {
            return new ExpressionCheckDto(false, exception.Message, []);
        }
    }

    // ---- definitions ----------------------------------------------------------------------------

    public async Task<IReadOnlyList<ProcessDefinitionDto>> ListAsync(ProcessDefinitionFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var query = dbContext.ProcessDefinitions.AsNoTracking().Include(definition => definition.Versions).AsQueryable();
        if (!filter.IncludeInactive)
        {
            query = query.Where(definition => definition.IsActive);
        }
        if (filter.IsTemplate is { } isTemplate)
        {
            query = query.Where(definition => definition.IsTemplate == isTemplate);
        }
        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            query = query.Where(definition => definition.Category == filter.Category);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(definition => definition.Code.ToLower().Contains(search) || definition.Name.ToLower().Contains(search));
        }
        var definitions = await query.OrderBy(definition => definition.Code).Take(500).ToListAsync(cancellationToken);
        return definitions.Select(ToDto).ToList();
    }

    public async Task<ProcessDefinitionDto> GetAsync(string processCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: false, cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> CreateAsync(CreateProcessRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var code = Guard.Code(request.Code, "Process code");
        if (await dbContext.ProcessDefinitions.AnyAsync(definition => definition.Code == code, cancellationToken))
        {
            throw new ConflictException($"A process with code {code} already exists.");
        }
        string graphJson;
        if (!string.IsNullOrWhiteSpace(request.CopyFromProcessCode))
        {
            var source = await LoadAsync(request.CopyFromProcessCode, tracking: false, cancellationToken);
            var sourceVersion = source.ActiveVersion ?? source.Versions.OrderByDescending(version => version.VersionNumber).First();
            graphJson = sourceVersion.GraphJson;
        }
        else if (!string.IsNullOrWhiteSpace(request.GraphJson))
        {
            graphJson = NormalizeGraph(request.GraphJson);
        }
        else
        {
            graphJson = ProcessGraph.Empty().ToJson();
        }
        var definition = new ProcessDefinition(
            code,
            request.Name,
            request.Description,
            request.Category,
            request.IsTemplate,
            request.PlantId,
            graphJson,
            guard.ActorName);
        dbContext.ProcessDefinitions.Add(definition);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessDefinition), definition.Id.ToString(), $"Process {code} created");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> UpdateAsync(string processCode, UpdateProcessRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        dbContext.ExpectVersion(definition, request.Version);
        definition.Update(request.Name, request.Description, request.Category, request.IsTemplate, request.PlantId);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> SetActiveAsync(string processCode, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        definition.SetActive(isActive);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProcessDefinition),
            definition.Id.ToString(),
            $"Process {definition.Code} {(isActive ? "activated" : "deactivated")}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    // ---- graphs ---------------------------------------------------------------------------------

    public async Task<ProcessGraphDto> GetGraphAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: false, cancellationToken);
        var version = PickVersion(definition, versionNumber);
        return ToGraphDto(definition, version);
    }

    public async Task<ProcessGraphDto> SaveGraphAsync(string processCode, SaveGraphRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        dbContext.ExpectVersion(definition, request.DefinitionVersion);
        var draft = definition.Draft
            ?? throw new DomainException($"Process {definition.Code} has no draft; create a draft first.");
        DemandNotProtectedByOthers(draft);
        draft.ChangeDesign(NormalizeGraph(request.GraphJson), request.ChangeNote, guard.ActorName);
        // Touch the definition so concurrent designers are detected.
        definition.Update(definition.Name, definition.Description, definition.Category, definition.IsTemplate, definition.PlantId);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToGraphDto(definition, draft);
    }

    /// <summary>A protected design can be changed or discarded only by the user who protected it.</summary>
    private void DemandNotProtectedByOthers(ProcessDefinitionVersion draft)
    {
        var protectedBy = draft.Graph().ProtectedBy;
        if (!string.IsNullOrWhiteSpace(protectedBy)
            && !string.Equals(protectedBy, guard.ActorName, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException($"This design is protected by {protectedBy}. Only they can change it until they remove the protection.");
        }
    }

    /// <summary>Parses the design and writes it back in the canonical form (so stored designs are always well-formed).</summary>
    private static string NormalizeGraph(string graphJson)
    {
        var graph = ProcessGraph.FromJson(graphJson);
        if (graph.Nodes.Count > ProcessGraph.MaximumNodes)
        {
            throw new DomainException($"A process can have at most {ProcessGraph.MaximumNodes} steps.");
        }
        return graph.ToJson();
    }

    public async Task<ValidationResultDto> ValidateAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: false, cancellationToken);
        var version = PickVersion(definition, versionNumber);
        return ToValidationResult(await ValidateWithCustomItemsAsync(version.Graph(), cancellationToken));
    }

    public async Task<ValidationResultDto> ValidateGraphJsonAsync(string graphJson, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        return ToValidationResult(await ValidateWithCustomItemsAsync(ProcessGraph.FromJson(graphJson), cancellationToken));
    }

    /// <summary>
    /// The structural checks of the design plus a check of every custom operation step: the operation must be
    /// published and active, its required settings given, and connections must use its outcomes.
    /// </summary>
    private async Task<IReadOnlyList<GraphIssue>> ValidateWithCustomItemsAsync(ProcessGraph graph, CancellationToken cancellationToken)
    {
        var issues = graph.Validate(library).ToList();
        foreach (var node in graph.Nodes.Where(node => node.Type == ActivityTypes.CustomOperation))
        {
            var operationCode = node.Setting("operationCode");
            if (operationCode is null)
            {
                continue;
            }
            var operation = await dbContext.CustomDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(
                    definition => definition.Kind == MES.Domain.Custom.CustomKind.Operation && definition.Code == operationCode.ToUpper(),
                    cancellationToken);
            if (operation?.PublishedJson is null || !operation.IsActive)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Custom operation '{operationCode}' does not exist, is not published or is switched off."));
                continue;
            }
            var body = MES.ProcessEngine.Custom.CustomJson.Read<MES.ProcessEngine.Custom.CustomOperationBody>(operation.PublishedJson);
            foreach (var setting in body.Settings.Where(setting => setting.IsRequired && string.IsNullOrWhiteSpace(setting.DefaultValue)))
            {
                if (node.Setting(MES.ProcessEngine.Custom.CustomValidation.OperationArgumentPrefix + setting.Name) is null)
                {
                    issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"'{setting.Label ?? setting.Name}' of custom operation {operation.Code} is required."));
                }
            }
            foreach (var edge in graph.Outgoing(node.Id).Where(edge => !edge.IsErrorPath && !string.IsNullOrWhiteSpace(edge.Outcome)))
            {
                if (!body.Outcomes.Contains(edge.Outcome!, StringComparer.OrdinalIgnoreCase))
                {
                    issues.Add(new GraphIssue(
                        GraphIssueSeverity.Warning,
                        node.Id,
                        $"Connection outcome '{edge.Outcome}' is not an outcome of custom operation {operation.Code} ({string.Join(", ", body.Outcomes)})."));
                }
            }
        }
        return issues;
    }

    // ---- versions -------------------------------------------------------------------------------

    public async Task<ProcessDefinitionDto> CreateDraftAsync(string processCode, CreateDraftRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        var draft = definition.CreateDraft(request.FromVersionNumber, request.ChangeNote, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessDefinition), definition.Id.ToString(), $"Process {definition.Code}: draft version {draft.VersionNumber} created");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> DiscardDraftAsync(string processCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        var draft = definition.Draft ?? throw new DomainException($"Process {definition.Code} has no draft.");
        DemandNotProtectedByOthers(draft);
        definition.DiscardDraft();
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessDefinition), definition.Id.ToString(), $"Process {definition.Code}: draft version {draft.VersionNumber} discarded");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> ReleaseAsync(string processCode, int versionNumber, ReleaseRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        var version = definition.GetVersion(versionNumber);
        var issues = (await ValidateWithCustomItemsAsync(version.Graph(), cancellationToken)).Where(issue => issue.Severity == GraphIssueSeverity.Error).ToList();
        if (issues.Count > 0)
        {
            throw new DomainException(
                $"Version {versionNumber} has {issues.Count} error(s) and cannot be released: " + string.Join(" ", issues.Take(3).Select(issue => issue.Message)));
        }
        var releaseGraph = version.Graph();
        if (releaseGraph.TestCases.Count > 0)
        {
            var testRun = await RunTestCasesAsync(releaseGraph, cancellationToken);
            if (testRun.Failed > 0)
            {
                var failedNames = string.Join(", ", testRun.Results.Where(result => !result.Passed).Take(3).Select(result => result.TestCaseName));
                throw new DomainException(
                    $"Version {versionNumber} cannot be released: {testRun.Failed} of {testRun.Total} test case(s) fail ({failedNames}). Run the tests in the Process Builder.");
            }
        }
        var previousActive = definition.ActiveVersionNumber;
        definition.Release(versionNumber, request.ReleaseNote, clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProcessDefinition),
            definition.Id.ToString(),
            $"Process {definition.Code}: version {versionNumber} released and active" + (previousActive is null ? "" : $" (was {previousActive})"));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> RollbackAsync(string processCode, int versionNumber, RollbackRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        var previousActive = definition.ActiveVersionNumber;
        definition.Rollback(versionNumber, request.Reason);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProcessDefinition),
            definition.Id.ToString(),
            $"Process {definition.Code}: rolled back from version {previousActive} to {versionNumber}: {request.Reason}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<ProcessDefinitionDto> RetireAsync(string processCode, int versionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: true, cancellationToken);
        definition.Retire(versionNumber, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessDefinition), definition.Id.ToString(), $"Process {definition.Code}: version {versionNumber} retired");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    // ---- simulation -----------------------------------------------------------------------------

    public async Task<SimulationResultDto> SimulateAsync(SimulateRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        return await SimulateWithoutPermissionCheckAsync(request, cancellationToken);
    }

    private async Task<SimulationResultDto> SimulateWithoutPermissionCheckAsync(SimulateRequest request, CancellationToken cancellationToken)
    {
        var graph = ProcessGraph.FromJson(request.GraphJson);
        var inputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, text) in request.Inputs ?? [])
        {
            var declared = graph.Variables.FirstOrDefault(variable => string.Equals(variable.Name, name, StringComparison.OrdinalIgnoreCase));
            if (declared is null)
            {
                throw new DomainException($"The process has no variable '{name}'.");
            }
            if (!ProcessVariables.TryConvert(text, declared.Type, out var converted))
            {
                throw new DomainException($"'{text}' is not a valid {declared.Type} for '{name}'.");
            }
            inputs[declared.Name] = converted;
        }
        // Subprocess steps simulate the active (or newest) design of the other process.
        var subprocessGraphs = new Dictionary<string, ProcessGraph?>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in graph.Nodes.Where(node => node.Type == ActivityTypes.Subprocess))
        {
            if (node.Setting("processCode") is { } processCode && !subprocessGraphs.ContainsKey(processCode))
            {
                var child = await dbContext.ProcessDefinitions.AsNoTracking()
                    .Include(definition => definition.Versions)
                    .FirstOrDefaultAsync(definition => definition.Code == processCode.ToUpper(), cancellationToken);
                var childVersion = child?.ActiveVersion ?? child?.Versions.OrderByDescending(version => version.VersionNumber).FirstOrDefault();
                subprocessGraphs[processCode] = childVersion?.Graph();
            }
        }
        var simulator = new ProcessSimulator(
            library,
            services,
            processCode => subprocessGraphs.TryGetValue(processCode, out var childGraph) ? childGraph : null);
        return await simulator.RunAsync(
            graph,
            inputs,
            request.StepValues ?? new Dictionary<string, string>(),
            request.Breakpoints ?? [],
            request.StepByStep,
            request.Session,
            guard.ActorName,
            clock.UtcNow,
            cancellationToken,
            request.BreakpointConditions);
    }

    // ---- test cases -----------------------------------------------------------------------------

    public async Task<ProcessTestRunDto> RunTestsAsync(string graphJson, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        return await RunTestCasesAsync(ProcessGraph.FromJson(graphJson), cancellationToken);
    }

    public async Task<ProcessTestRunDto> RunTestsAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Design, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: false, cancellationToken);
        return await RunTestCasesAsync(PickVersion(definition, versionNumber).Graph(), cancellationToken);
    }

    /// <summary>Runs every test case of the design in the simulator and compares the end of the run with what the test expects.</summary>
    private async Task<ProcessTestRunDto> RunTestCasesAsync(ProcessGraph graph, CancellationToken cancellationToken)
    {
        var graphJson = graph.ToJson();
        var results = new List<ProcessTestResultDto>();
        foreach (var testCase in graph.TestCases)
        {
            var failures = new List<string>();
            var actualStatus = "Not run";
            var stepsRun = 0;
            try
            {
                var simulation = await SimulateWithoutPermissionCheckAsync(
                    new SimulateRequest(graphJson, testCase.Inputs, testCase.StepValues, [], false, null),
                    cancellationToken);
                actualStatus = simulation.Status.ToString();
                stepsRun = simulation.Steps.Count;
                CompareWithExpectation(testCase, simulation, failures);
            }
            catch (DomainException exception)
            {
                failures.Add($"The test could not run: {exception.Message}");
            }
            results.Add(new ProcessTestResultDto(testCase.Id, testCase.Name, failures.Count == 0, actualStatus, stepsRun, failures));
        }
        var passedCount = results.Count(result => result.Passed);
        return new ProcessTestRunDto(results.Count, passedCount, results.Count - passedCount, results);
    }

    private static void CompareWithExpectation(ProcessTestCase testCase, SimulationResultDto simulation, List<string> failures)
    {
        if (!string.Equals(simulation.Status.ToString(), testCase.ExpectedStatus, StringComparison.OrdinalIgnoreCase))
        {
            var errorText = string.IsNullOrWhiteSpace(simulation.ErrorMessage) ? string.Empty : $" ({simulation.ErrorMessage})";
            failures.Add($"Expected status {testCase.ExpectedStatus} but the run ended as {simulation.Status}{errorText}.");
        }
        var finalVariables = ProcessVariables.FromJson(simulation.VariablesJson);
        foreach (var (variableName, expectedText) in testCase.ExpectedVariables)
        {
            var actualText = finalVariables.TryGetValue(variableName, out var actualValue)
                ? ExpressionValues.AsText(actualValue)
                : "(not set)";
            if (!string.Equals(actualText, expectedText, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Expected {variableName} = '{expectedText}' but it was '{actualText}'.");
            }
        }
        var visitedStepIds = simulation.Steps.Select(step => step.NodeId).ToHashSet(StringComparer.Ordinal);
        foreach (var stepId in testCase.ExpectedStepsVisited.Where(stepId => !visitedStepIds.Contains(stepId)))
        {
            failures.Add($"Step '{stepId}' should have run but did not.");
        }
        foreach (var stepId in testCase.ExpectedStepsNotVisited.Where(stepId => visitedStepIds.Contains(stepId)))
        {
            failures.Add($"Step '{stepId}' should not have run but did.");
        }
    }

    // ---- triggers -------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ProcessTriggerDto>> TriggersAsync(string processCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Read, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: false, cancellationToken);
        var triggers = await dbContext.ProcessTriggers.AsNoTracking()
            .Where(trigger => trigger.ProcessDefinitionId == definition.Id)
            .OrderBy(trigger => trigger.Kind)
            .ToListAsync(cancellationToken);
        return triggers.Select(trigger => ToDto(trigger, definition.Code)).ToList();
    }

    public async Task<ProcessTriggerDto> AddTriggerAsync(string processCode, TriggerRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var definition = await LoadAsync(processCode, tracking: false, cancellationToken);
        var trigger = new ProcessTrigger(
            definition.Id,
            request.Kind,
            request.IntervalMinutes,
            ParseTime(request.DailyAtUtc),
            request.EventName,
            request.ConditionExpression,
            request.InputJson,
            clock.UtcNow);
        dbContext.ProcessTriggers.Add(trigger);
        audit.Record(AuditAction.BusinessEvent, nameof(ProcessTrigger), trigger.Id.ToString(), $"Process {definition.Code}: {request.Kind} trigger added");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(trigger, definition.Code);
    }

    public async Task<ProcessTriggerDto> UpdateTriggerAsync(Guid triggerId, TriggerRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var trigger = await LoadTriggerAsync(triggerId, cancellationToken);
        trigger.Change(request.IntervalMinutes, ParseTime(request.DailyAtUtc), request.EventName, request.ConditionExpression, request.InputJson, clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(trigger, await CodeOfAsync(trigger.ProcessDefinitionId, cancellationToken));
    }

    public async Task<ProcessTriggerDto> SetTriggerActiveAsync(Guid triggerId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Process.Release, cancellationToken);
        var trigger = await LoadTriggerAsync(triggerId, cancellationToken);
        trigger.SetActive(isActive, clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(trigger, await CodeOfAsync(trigger.ProcessDefinitionId, cancellationToken));
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<ProcessDefinition> LoadAsync(string processCode, bool tracking, CancellationToken cancellationToken)
    {
        var code = (processCode ?? string.Empty).Trim().ToUpperInvariant();
        var query = dbContext.ProcessDefinitions.Include(definition => definition.Versions).AsQueryable();
        if (!tracking)
        {
            query = query.AsNoTracking();
        }
        return await query.FirstOrDefaultAsync(definition => definition.Code == code, cancellationToken)
            ?? throw new NotFoundException("Process", processCode ?? string.Empty);
    }

    private async Task<ProcessTrigger> LoadTriggerAsync(Guid triggerId, CancellationToken cancellationToken)
    {
        return await dbContext.ProcessTriggers.FirstOrDefaultAsync(trigger => trigger.Id == triggerId, cancellationToken)
            ?? throw new NotFoundException("Trigger", triggerId);
    }

    private async Task<string> CodeOfAsync(Guid definitionId, CancellationToken cancellationToken)
    {
        return await dbContext.ProcessDefinitions.AsNoTracking()
            .Where(definition => definition.Id == definitionId)
            .Select(definition => definition.Code)
            .FirstAsync(cancellationToken);
    }

    private static TimeOnly? ParseTime(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        return TimeOnly.TryParse(text, out var time) ? time : throw new DomainException($"'{text}' is not a time of day (HH:mm).");
    }

    private static ProcessDefinitionVersion PickVersion(ProcessDefinition definition, int? versionNumber)
    {
        if (versionNumber is { } number)
        {
            return definition.GetVersion(number);
        }
        return definition.Draft ?? definition.ActiveVersion ?? definition.Versions.OrderByDescending(version => version.VersionNumber).First();
    }

    private static ProcessGraphDto ToGraphDto(ProcessDefinition definition, ProcessDefinitionVersion version)
    {
        return new ProcessGraphDto(
            definition.Code,
            version.VersionNumber,
            version.Status,
            version.GraphJson,
            version.ChangeNote,
            version.LastEditedBy,
            definition.Version);
    }

    private static ValidationResultDto ToValidationResult(IReadOnlyList<GraphIssue> issues)
    {
        return new ValidationResultDto(
            issues.All(issue => issue.Severity != GraphIssueSeverity.Error),
            issues.Select(issue => new GraphIssueDto(issue.Severity.ToString(), issue.NodeId, issue.Message)).ToList());
    }

    internal static ProcessDefinitionDto ToDto(ProcessDefinition definition)
    {
        return new ProcessDefinitionDto(
            definition.Id,
            definition.Version,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.Category,
            definition.IsTemplate,
            definition.PlantId,
            definition.IsActive,
            definition.ActiveVersionNumber,
            definition.Versions.Max(version => version.VersionNumber),
            definition.Draft is not null,
            definition.Versions
                .OrderByDescending(version => version.VersionNumber)
                .Select(version => new ProcessVersionSummaryDto(
                    version.VersionNumber,
                    version.Status,
                    version.ChangeNote,
                    version.LastEditedBy,
                    version.ReleasedBy,
                    version.ReleasedAtUtc,
                    version.ReleaseNote,
                    version.VersionNumber == definition.ActiveVersionNumber))
                .ToList());
    }

    private static ProcessTriggerDto ToDto(ProcessTrigger trigger, string processCode)
    {
        return new ProcessTriggerDto(
            trigger.Id,
            trigger.Version,
            trigger.ProcessDefinitionId,
            processCode,
            trigger.Kind,
            trigger.IntervalMinutes,
            trigger.DailyAtUtc?.ToString("HH:mm"),
            trigger.EventName,
            trigger.ConditionExpression,
            trigger.InputJson,
            trigger.IsActive,
            trigger.NextRunAtUtc,
            trigger.LastRunAtUtc,
            trigger.LastResult);
    }
}
