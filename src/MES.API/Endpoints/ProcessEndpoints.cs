using MES.Domain.ProcessEngine;
using MES.ProcessEngine;
using MES.RuleEngine;

namespace MES.API.Endpoints;

/// <summary>A process design checked without being saved.</summary>
internal sealed record ValidateGraphRequest(string GraphJson);

/// <summary>
/// Process engineering: the designer API (used by the standalone Process Builder), the process runtime, the
/// task inbox and the business rules.
/// </summary>
internal static class ProcessEndpoints
{
    public static RouteGroupBuilder MapProcessEndpoints(this RouteGroupBuilder api)
    {
        var processes = api.MapGroup("/processes");
        MapDesigner(processes.MapGroup("").WithTags("Process engineering: designer"));
        MapRuntime(processes.MapGroup("").WithTags("Process engineering: runtime"));
        MapRules(api.MapGroup("/rules").WithTags("Business rules"));
        return api;
    }

    private static void MapDesigner(RouteGroupBuilder group)
    {
        group.MapGet(
            "/activities",
            (IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.ActivitiesAsync(cancellationToken))
            .WithSummary("The activity palette: every activity type with its settings (process.read).");
        group.MapGet(
            "/functions",
            (IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.FunctionsAsync(cancellationToken))
            .WithSummary("The functions that can be used in conditions and expressions.");
        group.MapPost(
            "/expressions/check",
            (ExpressionCheckRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.CheckExpressionAsync(request, cancellationToken));
        group.MapPost(
            "/validate",
            (ValidateGraphRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.ValidateGraphJsonAsync(request.GraphJson, cancellationToken))
            .WithSummary("Checks a process design without saving it.");
        group.MapPost(
            "/simulate",
            (SimulateRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.SimulateAsync(request, cancellationToken))
            .WithSummary("Runs or debugs a design in memory (breakpoints, step by step). Nothing is saved and no real action happens.");

        group.MapGet(
            "/definitions",
            (
                string? search,
                bool? isTemplate,
                string? category,
                bool? includeInactive,
                IProcessDesignService designService,
                CancellationToken cancellationToken)
            => designService.ListAsync(
                new ProcessDefinitionFilter(search, isTemplate, category, includeInactive ?? false),
                cancellationToken));
        group.MapGet(
            "/definitions/{processCode}",
            (string processCode, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.GetAsync(processCode, cancellationToken));
        group.MapPost(
            "/definitions",
            (CreateProcessRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.CreateAsync(request, cancellationToken))
            .WithSummary("Creates a process (empty, or copied from a template) with a first draft (process.design).");
        group.MapPut(
            "/definitions/{processCode}",
            (string processCode, UpdateProcessRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.UpdateAsync(processCode, request, cancellationToken));
        group.MapPost(
            "/definitions/{processCode}/active",
            (string processCode, ActiveRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.SetActiveAsync(processCode, request.Active, cancellationToken));

        group.MapGet(
            "/definitions/{processCode}/graph",
            (string processCode, int? version, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.GetGraphAsync(processCode, version, cancellationToken));
        group.MapPut(
            "/definitions/{processCode}/graph",
            (string processCode, SaveGraphRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.SaveGraphAsync(processCode, request, cancellationToken))
            .WithSummary("Saves the design of the draft version (the visual builder saves here).");
        group.MapGet(
            "/definitions/{processCode}/validation",
            (string processCode, int? version, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.ValidateAsync(processCode, version, cancellationToken));
        group.MapPost(
            "/definitions/{processCode}/draft",
            (string processCode, CreateDraftRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.CreateDraftAsync(processCode, request, cancellationToken));
        group.MapDelete(
            "/definitions/{processCode}/draft",
            (string processCode, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.DiscardDraftAsync(processCode, cancellationToken));
        group.MapPost(
            "/definitions/{processCode}/versions/{version:int}/release",
            (string processCode, int version, ReleaseRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.ReleaseAsync(processCode, version, request, cancellationToken))
            .WithSummary("Releases a draft version: it becomes the active version. The last editor cannot release it (process.release).");
        group.MapPost(
            "/definitions/{processCode}/versions/{version:int}/rollback",
            (string processCode, int version, RollbackRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.RollbackAsync(processCode, version, request, cancellationToken));
        group.MapPost(
            "/definitions/{processCode}/versions/{version:int}/retire",
            (string processCode, int version, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.RetireAsync(processCode, version, cancellationToken));

        group.MapPost(
            "/tests/run",
            (RunTestsRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.RunTestsAsync(request.GraphJson, cancellationToken))
            .WithSummary("Runs the saved test cases of a design given as JSON (nothing is saved).");
        group.MapPost(
            "/definitions/{processCode}/tests/run",
            (string processCode, int? version, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.RunTestsAsync(processCode, version, cancellationToken))
            .WithSummary("Runs the saved test cases of a stored version.");
        group.MapGet(
            "/search",
            (string text, bool? includeHistory, IProcessLibraryService libraryService, CancellationToken cancellationToken)
                => libraryService.SearchAsync(text, includeHistory ?? false, cancellationToken))
            .WithSummary("Finds text in the designs of all processes: steps, settings, conditions, variables, tests (process.read).");
        group.MapGet(
            "/definitions/{processCode}/where-used",
            (string processCode, IProcessLibraryService libraryService, CancellationToken cancellationToken)
                => libraryService.WhereUsedAsync(processCode, cancellationToken))
            .WithSummary("Which processes, triggers and rules use this process, and how many instances exist.");
        group.MapGet(
            "/definitions/{processCode}/package",
            (string processCode, int? version, IProcessLibraryService libraryService, CancellationToken cancellationToken)
                => libraryService.ExportAsync(processCode, version, cancellationToken))
            .WithSummary("Exports a version as a package (design plus checksum) that can be imported in another environment.");
        group.MapPost(
            "/packages/import",
            (ImportPackageRequest request, IProcessLibraryService libraryService, CancellationToken cancellationToken)
                => libraryService.ImportAsync(request, cancellationToken))
            .WithSummary("Imports a package: a new process, or a new draft version of an existing one (process.design).");
        group.MapGet(
            "/definitions/{processCode}/documentation",
            async (string processCode, int? version, IProcessLibraryService libraryService, CancellationToken cancellationToken)
                => Results.Text(await libraryService.DocumentAsync(processCode, version, cancellationToken), "text/markdown"))
            .WithSummary("The documentation of a design as Markdown.");

        group.MapGet(
            "/definitions/{processCode}/triggers",
            (string processCode, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.TriggersAsync(processCode, cancellationToken));
        group.MapPost(
            "/definitions/{processCode}/triggers",
            (string processCode, TriggerRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.AddTriggerAsync(processCode, request, cancellationToken));
        group.MapPut(
            "/triggers/{triggerId:guid}",
            (Guid triggerId, TriggerRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.UpdateTriggerAsync(triggerId, request, cancellationToken));
        group.MapPost(
            "/triggers/{triggerId:guid}/active",
            (Guid triggerId, ActiveRequest request, IProcessDesignService designService, CancellationToken cancellationToken)
                => designService.SetTriggerActiveAsync(triggerId, request.Active, cancellationToken));
    }

    private static void MapRuntime(RouteGroupBuilder group)
    {
        group.MapPost(
            "/instances",
            (StartProcessRequest request, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.StartAsync(request, cancellationToken))
            .WithSummary("Starts the active version of a process (process.execute).");
        group.MapGet(
            "/instances",
            (
                string? processCode,
                ProcessInstanceStatus? status,
                string? businessKey,
                DateTimeOffset? fromUtc,
                int? take,
                IProcessExecutionService executionService,
                CancellationToken cancellationToken)
            => executionService.InstancesAsync(
                new InstanceFilter(processCode, status, businessKey, fromUtc, take ?? 100),
                cancellationToken));
        group.MapGet(
            "/instances/{instanceId:guid}",
            (Guid instanceId, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.InstanceAsync(instanceId, cancellationToken))
            .WithSummary("One instance with its variables, steps (also from the historical database) and tasks.");
        group.MapPost(
            "/instances/{instanceId:guid}/cancel",
            (Guid instanceId, CancelInstanceRequest request, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.CancelAsync(instanceId, request, cancellationToken));
        group.MapPost(
            "/instances/{instanceId:guid}/suspend",
            (Guid instanceId, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.SuspendAsync(instanceId, cancellationToken));
        group.MapPost(
            "/instances/{instanceId:guid}/resume",
            (Guid instanceId, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.ResumeAsync(instanceId, cancellationToken));

        group.MapGet(
            "/tasks",
            (
                bool? mineOnly,
                ProcessTaskStatus? status,
                ProcessTaskKind? kind,
                Guid? processInstanceId,
                int? take,
                IProcessExecutionService executionService,
                CancellationToken cancellationToken)
            => executionService.TasksAsync(
                new TaskFilter(mineOnly ?? true, status, kind, processInstanceId, take ?? 100),
                cancellationToken))
            .WithSummary("The task inbox: approvals and inputs waiting for the signed-in user's roles.");
        group.MapPost(
            "/tasks/{taskId:guid}/decision",
            (Guid taskId, DecideTaskRequest request, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.DecideAsync(taskId, request, cancellationToken));
        group.MapPost(
            "/tasks/{taskId:guid}/input",
            (Guid taskId, SubmitInputRequest request, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.SubmitInputAsync(taskId, request, cancellationToken));
        group.MapPost(
            "/events",
            (PublishEventRequest request, IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.PublishEventAsync(request, cancellationToken))
            .WithSummary("Publishes an event: waiting processes continue and event triggers start processes.");
        group.MapGet(
            "/dashboard",
            (IProcessExecutionService executionService, CancellationToken cancellationToken)
                => executionService.DashboardAsync(cancellationToken));
    }

    private static void MapRules(RouteGroupBuilder group)
    {
        group.MapGet(
            "/trigger-points",
            (IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.TriggerPointsAsync(cancellationToken))
            .WithSummary("Where rules can act, and which facts a condition can use at each point (rules.read).");
        group.MapGet(
            "",
            (
                string? triggerPoint,
                RuleStatus? status,
                string? search,
                IBusinessRuleService ruleService,
                CancellationToken cancellationToken)
            => ruleService.ListAsync(new RuleFilter(triggerPoint, status, search), cancellationToken));
        group.MapGet(
            "/{code}",
            (string code, IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.GetAsync(code, cancellationToken));
        group.MapPost(
            "",
            (RuleRequest request, IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.CreateAsync(request, cancellationToken))
            .WithSummary("Creates a draft rule (rules.manage). A rule only acts after it is activated.");
        group.MapPut(
            "/{code}",
            (string code, RuleRequest request, IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.UpdateAsync(code, request, cancellationToken));
        group.MapPost(
            "/{code}/activate",
            (string code, IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.ActivateAsync(code, cancellationToken))
            .WithSummary("Activates a rule. The last editor cannot activate it (rules.activate).");
        group.MapPost(
            "/{code}/deactivate",
            (string code, IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.DeactivateAsync(code, cancellationToken));
        group.MapPost(
            "/test",
            (RuleTestRequest request, IBusinessRuleService ruleService, CancellationToken cancellationToken)
                => ruleService.TestAsync(request, cancellationToken))
            .WithSummary("Tries a condition against given facts without acting.");
        group.MapGet(
            "/evaluations",
            (
                string? ruleCode,
                string? triggerPoint,
                DateTimeOffset? fromUtc,
                int? take,
                IBusinessRuleService ruleService,
                CancellationToken cancellationToken)
            => ruleService.EvaluationsAsync(
                new RuleEvaluationFilter(ruleCode, triggerPoint, fromUtc, take ?? 100),
                cancellationToken))
            .WithSummary("Which rules matched and what they did (live and historical database).");
    }
}
