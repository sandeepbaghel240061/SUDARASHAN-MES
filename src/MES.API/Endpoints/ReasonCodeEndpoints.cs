using MES.Domain.ReasonCodes;
using MES.ReasonCodes;

namespace MES.API.Endpoints;

/// <summary>The shared reason catalog, Pareto analysis across modules, reasons for machine stops and the import of old free-text reasons.</summary>
internal static class ReasonCodeEndpoints
{
    public static RouteGroupBuilder MapReasonCodeEndpoints(this RouteGroupBuilder api)
    {
        var reasonCodes = api.MapGroup("/reason-codes").WithTags("Reason codes");

        reasonCodes.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                ReasonCategory? category,
                ReasonContext? context,
                bool? activeOnly,
                string? culture,
                IReasonCodeCatalogService service,
                CancellationToken cancellationToken)
                => service.ListAsync(
                    pageQuery.ToRequest(),
                    new ReasonCodeFilter(category, context, activeOnly ?? false, culture),
                    cancellationToken));
        reasonCodes.MapGet(
            "/choices",
            (ReasonContext context, string? culture, IReasonCodeCatalogService service, CancellationToken cancellationToken)
                => service.ChoicesAsync(context, culture, cancellationToken))
            .WithSummary("Active codes a picker offers in one context, in the person's language, with the path through the hierarchy.");
        reasonCodes.MapGet(
            "/{id:guid}",
            (Guid id, IReasonCodeCatalogService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        reasonCodes.MapPost(
            "",
            async (CreateReasonCodeRequest request, IReasonCodeCatalogService service, CancellationToken cancellationToken) =>
            {
                var created = await service.CreateAsync(request, cancellationToken);
                return Results.Created($"/api/v1/reason-codes/{created.Id}", created);
            });
        reasonCodes.MapPut(
            "/{id:guid}",
            (Guid id, UpdateReasonCodeRequest request, IReasonCodeCatalogService service, CancellationToken cancellationToken)
                => service.UpdateAsync(id, request, cancellationToken));
        reasonCodes.MapPost(
            "/{id:guid}/active",
            (Guid id, ReasonCodeActiveRequest request, IReasonCodeCatalogService service, CancellationToken cancellationToken)
                => service.SetActiveAsync(id, request.IsActive, cancellationToken))
            .WithSummary("Retire a code (not offered any more, history keeps it) or bring it back.");
        reasonCodes.MapPut(
            "/{id:guid}/translations",
            (Guid id, ReasonCodeTranslationRequest request, IReasonCodeCatalogService service, CancellationToken cancellationToken)
                => service.SetTranslationAsync(id, request, cancellationToken))
            .WithSummary("Set the name and description in one language; an empty name removes the translation.");
        reasonCodes.MapPost(
            "/seed-defaults",
            (IReasonCodeCatalogService service, CancellationToken cancellationToken) => service.SeedDefaultsAsync(cancellationToken))
            .WithSummary("Load the starter catalog; codes that exist are left as they are.");

        reasonCodes.MapGet(
            "/usages",
            (
                [AsParameters] PageQuery pageQuery,
                [AsParameters] UsageQuery query,
                IReasonAnalysisService service,
                CancellationToken cancellationToken)
                => service.UsagesAsync(pageQuery.ToRequest(), query.ToFilter(), cancellationToken))
            .WithSummary("Recorded reasons of all modules, newest first. With onlyWithQualityCase=true only the ones that raised or belong to a nonconformance.");
        reasonCodes.MapGet(
            "/pareto",
            (
                DateTimeOffset? fromUtc,
                DateTimeOffset? toUtc,
                ReasonCategory? category,
                ReasonContext? context,
                Guid? plantId,
                Guid? machineId,
                Guid? materialId,
                ReasonMeasure? measure,
                bool? groupByParent,
                int? top,
                IReasonAnalysisService service,
                CancellationToken cancellationToken)
                => service.ParetoAsync(
                    new ParetoRequest(
                        fromUtc,
                        toUtc,
                        category,
                        context,
                        plantId,
                        machineId,
                        materialId,
                        measure ?? ReasonMeasure.Occurrences,
                        groupByParent ?? false,
                        top ?? 20),
                    cancellationToken))
            .WithSummary("Pareto of reasons across modules by occurrences, quantity or minutes (live and historical data).");
        reasonCodes.MapGet(
            "/summary",
            (DateTimeOffset? fromUtc, DateTimeOffset? toUtc, IReasonAnalysisService service, CancellationToken cancellationToken)
                => service.ContextSummaryAsync(fromUtc, toUtc, cancellationToken))
            .WithSummary("How each module uses the catalog.");

        reasonCodes.MapGet(
            "/downtime/periods",
            (
                Guid? machineId,
                DateTimeOffset? fromUtc,
                DateTimeOffset? toUtc,
                bool? onlyWithoutReason,
                IDowntimeReasonService service,
                CancellationToken cancellationToken)
                => service.PeriodsAsync(machineId, fromUtc, toUtc, onlyWithoutReason ?? false, cancellationToken))
            .WithSummary("Periods in which machines were down or idle, with the reason when given.");
        reasonCodes.MapPost(
            "/downtime/assign",
            (AssignDowntimeReasonRequest request, IDowntimeReasonService service, CancellationToken cancellationToken)
                => service.AssignAsync(request, cancellationToken))
            .WithSummary("Give a machine stop its reason (reasoncodes.record).");

        reasonCodes.MapPost(
            "/import/legacy-scrap",
            (ILegacyReasonImporter importer, CancellationToken cancellationToken) => importer.ImportScrapHistoryAsync(cancellationToken))
            .WithSummary("Turn free-text scrap reasons of old production reports into catalog codes and recorded events. Safe to repeat.");
        return api;
    }

    private sealed record UsageQuery(
        ReasonCategory? Category,
        ReasonContext? Context,
        Guid? ReasonCodeId,
        Guid? PlantId,
        Guid? MachineId,
        Guid? MaterialId,
        Guid? ProductionOrderId,
        Guid? NonconformanceId,
        DateTimeOffset? FromUtc,
        DateTimeOffset? ToUtc,
        bool? OnlyWithQualityCase)
    {
        public ReasonUsageFilter ToFilter() => new(
            Category,
            Context,
            ReasonCodeId,
            PlantId,
            MachineId,
            MaterialId,
            ProductionOrderId,
            NonconformanceId,
            FromUtc,
            ToUtc,
            OnlyWithQualityCase ?? false);
    }
}
