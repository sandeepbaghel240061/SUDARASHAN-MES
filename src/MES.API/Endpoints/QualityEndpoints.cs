using MES.Domain.Quality;
using MES.Quality;

namespace MES.API.Endpoints;

internal static class QualityEndpoints
{
    public static RouteGroupBuilder MapQualityEndpoints(this RouteGroupBuilder api)
    {
        var quality = api.MapGroup("/quality");
        MapSetup(quality.MapGroup("").WithTags("Quality: defect codes and sampling plans"));
        MapPlans(quality.MapGroup("/plans").WithTags("Quality: inspection plans"));
        MapInspections(quality.MapGroup("/inspections").WithTags("Quality: inspection lots"));
        MapCheckpoints(api.MapGroup("/production/operations/{operationId:guid}/checkpoints").WithTags("Quality: operation checkpoints"));
        MapNonconformances(quality.MapGroup("/nonconformances").WithTags("Quality: nonconformances"));
        MapCorrectiveActions(quality.MapGroup("/capa").WithTags("Quality: CAPA (8D)"));
        MapAnalysis(quality.MapGroup("").WithTags("Quality: SPC and dashboard"));
        return api;
    }

    private static void MapSetup(RouteGroupBuilder group)
    {
        group.MapGet(
            "/defect-codes",
            (bool? includeInactive, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.DefectCodesAsync(includeInactive ?? false, cancellationToken));
        group.MapPost(
            "/defect-codes",
            (DefectCodeRequest request, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.CreateDefectCodeAsync(request, cancellationToken));
        group.MapPut(
            "/defect-codes/{id:guid}",
            (Guid id, DefectCodeRequest request, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.UpdateDefectCodeAsync(id, request, cancellationToken));
        group.MapPost(
            "/defect-codes/{id:guid}/active",
            (Guid id, ActiveRequest request, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.SetDefectCodeActiveAsync(id, request.Active, cancellationToken));
        group.MapGet(
            "/sampling-plans",
            (bool? includeInactive, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.SamplingPlansAsync(includeInactive ?? false, cancellationToken));
        group.MapPost(
            "/sampling-plans",
            (SamplingPlanRequest request, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.CreateSamplingPlanAsync(request, cancellationToken));
        group.MapPut(
            "/sampling-plans/{id:guid}",
            (Guid id, SamplingPlanRequest request, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.UpdateSamplingPlanAsync(id, request, cancellationToken));
        group.MapPost(
            "/sampling-plans/{id:guid}/active",
            (Guid id, ActiveRequest request, IQualitySetupService setupService, CancellationToken cancellationToken)
                => setupService.SetSamplingPlanActiveAsync(id, request.Active, cancellationToken));
        group
            .MapGet(
                "/sampling-plans/{id:guid}/sample",
                (Guid id, decimal lotQuantity, IQualitySetupService setupService, CancellationToken cancellationToken)
                    => setupService.PreviewSampleAsync(id, lotQuantity, cancellationToken))
            .WithSummary("Sample size and acceptance number the plan gives for a lot quantity.");
    }

    private static void MapPlans(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? materialId,
                InspectionType? inspectionType,
                InspectionPlanStatus? status,
                IInspectionPlanService planService,
                CancellationToken cancellationToken)
            => planService.ListAsync(
                pageQuery.ToRequest(),
                new InspectionPlanFilter(materialId, inspectionType, status),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IInspectionPlanService planService, CancellationToken cancellationToken)
                => planService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                (InspectionPlanRequest request, IInspectionPlanService planService, CancellationToken cancellationToken)
                    => planService.CreateAsync(request, cancellationToken))
            .WithSummary("Create version 1 of an inspection plan as a draft (quality.plan).");
        group.MapPut(
            "/{id:guid}",
            (Guid id, InspectionPlanHeaderRequest request, IInspectionPlanService planService, CancellationToken cancellationToken)
                => planService.UpdateHeaderAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/characteristics",
            (Guid id, InspectionCharacteristicRequest request, IInspectionPlanService planService, CancellationToken cancellationToken)
                => planService.AddCharacteristicAsync(id, request, cancellationToken));
        group.MapPut(
            "/{id:guid}/characteristics/{characteristicId:guid}",
            (
                Guid id,
                Guid characteristicId,
                InspectionCharacteristicRequest request,
                IInspectionPlanService planService,
                CancellationToken cancellationToken)
            => planService.UpdateCharacteristicAsync(id, characteristicId, request, cancellationToken));
        group.MapDelete(
            "/{id:guid}/characteristics/{characteristicId:guid}",
            (Guid id, Guid characteristicId, IInspectionPlanService planService, CancellationToken cancellationToken)
                => planService.RemoveCharacteristicAsync(id, characteristicId, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/release",
                (Guid id, IInspectionPlanService planService, CancellationToken cancellationToken)
                    => planService.ReleaseAsync(id, cancellationToken))
            .WithSummary("Release a draft (quality.decide; not by the person who last changed it). The previous release becomes obsolete.");
        group.MapPost(
            "/{id:guid}/new-version",
            (Guid id, IInspectionPlanService planService, CancellationToken cancellationToken)
                => planService.NewVersionAsync(id, cancellationToken));
        group.MapPost(
            "/{id:guid}/obsolete",
            (Guid id, IInspectionPlanService planService, CancellationToken cancellationToken)
                => planService.MakeObsoleteAsync(id, cancellationToken));
    }

    private static void MapInspections(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                InspectionLotStatus? status,
                InspectionType? inspectionType,
                Guid? materialId,
                Guid? materialLotId,
                Guid? productionOrderId,
                bool? openOnly,
                IInspectionService inspectionService,
                CancellationToken cancellationToken)
            => inspectionService.ListAsync(
                pageQuery.ToRequest(),
                new InspectionLotFilter(status, inspectionType, materialId, materialLotId, productionOrderId, openOnly ?? false),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IInspectionService inspectionService, CancellationToken cancellationToken)
                => inspectionService.GetAsync(id, cancellationToken));
        group
            .MapGet(
                "/by-lot/{materialLotId:guid}",
                (Guid materialLotId, IInspectionService inspectionService, CancellationToken cancellationToken)
                    => inspectionService.LotQualityAsync(materialLotId, cancellationToken))
            .WithSummary("Inspection lots and nonconformances of a material lot.");
        group
            .MapPost(
                "",
                (CreateInspectionLotRequest request, IInspectionService inspectionService, CancellationToken cancellationToken)
                    => inspectionService.CreateAsync(request, cancellationToken))
            .WithSummary("Create an inspection lot by hand from a released plan. Lots received into quarantine get one automatically.");
        group.MapPost(
            "/{id:guid}/results/{resultId:guid}/measurements",
            (
                Guid id,
                Guid resultId,
                RecordMeasurementsRequest request,
                IInspectionService inspectionService,
                CancellationToken cancellationToken)
            => inspectionService.RecordMeasurementsAsync(id, resultId, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/results/{resultId:guid}/attribute",
            (
                Guid id,
                Guid resultId,
                RecordAttributeRequest request,
                IInspectionService inspectionService,
                CancellationToken cancellationToken)
            => inspectionService.RecordAttributeAsync(id, resultId, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/results/{resultId:guid}/reset",
            (Guid id, Guid resultId, ReasonRequest body, IInspectionService inspectionService, CancellationToken cancellationToken)
                => inspectionService.ResetResultAsync(id, resultId, body.Reason, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/decision",
                (Guid id, UsageDecisionRequest request, IInspectionService inspectionService, CancellationToken cancellationToken)
                    => inspectionService.DecideAsync(id, request, cancellationToken))
            .WithSummary("Usage decision (quality.decide): Accept releases the lot, Reject rejects it and opens a nonconformance, AcceptWithDeviation releases it under a concession.");
        group.MapPost(
            "/{id:guid}/cancel",
            (Guid id, ReasonRequest body, IInspectionService inspectionService, CancellationToken cancellationToken)
                => inspectionService.CancelAsync(id, body.Reason, cancellationToken));
    }

    private static void MapCheckpoints(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "",
                (Guid operationId, ICheckpointService checkpointService, CancellationToken cancellationToken)
                    => checkpointService.ForOperationAsync(operationId, cancellationToken))
            .WithSummary("Routing quality checkpoints of an order operation, their latest results and whether the operation can be finished.");
        group
            .MapPost(
                "",
                (
                    Guid operationId,
                    CheckpointResultRequest request,
                    ICheckpointService checkpointService,
                    CancellationToken cancellationToken)
                => checkpointService.RecordAsync(operationId, request, cancellationToken))
            .WithSummary("Record a checkpoint result (quality.inspect). A failed mandatory checkpoint opens a nonconformance.");
    }

    private static void MapNonconformances(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                NonconformanceStatus? status,
                DefectSeverity? severity,
                NonconformanceSource? source,
                Guid? materialLotId,
                Guid? productionOrderId,
                Guid? supplierId,
                Guid? correctiveActionId,
                bool? openOnly,
                INonconformanceService nonconformanceService,
                CancellationToken cancellationToken)
            => nonconformanceService.ListAsync(
                pageQuery.ToRequest(),
                new NonconformanceFilter(
                    status,
                    severity,
                    source,
                    materialLotId,
                    productionOrderId,
                    supplierId,
                    correctiveActionId,
                    openOnly ?? false),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, INonconformanceService nonconformanceService, CancellationToken cancellationToken)
                => nonconformanceService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                (RaiseNonconformanceRequest request, INonconformanceService nonconformanceService, CancellationToken cancellationToken)
                    => nonconformanceService.RaiseAsync(request, cancellationToken))
            .WithSummary("Report a nonconformance (quality.report). blockLot = true blocks the lot as containment.");
        group.MapPut(
            "/{id:guid}",
            (
                Guid id,
                UpdateNonconformanceRequest request,
                INonconformanceService nonconformanceService,
                CancellationToken cancellationToken)
            => nonconformanceService.UpdateAsync(id, request, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/disposition",
                (Guid id, DispositionRequest request, INonconformanceService nonconformanceService, CancellationToken cancellationToken)
                    => nonconformanceService.DisposeAsync(id, request, cancellationToken))
            .WithSummary("Material review decision (quality.decide); UseAsIs releases the lot, Scrap and ReturnToSupplier reject it, other dispositions block it.");
        group.MapPost(
            "/{id:guid}/capa",
            (
                Guid id,
                LinkCorrectiveActionRequest request,
                INonconformanceService nonconformanceService,
                CancellationToken cancellationToken)
            => nonconformanceService.LinkCorrectiveActionAsync(id, request, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/close",
                (Guid id, CommentRequest request, INonconformanceService nonconformanceService, CancellationToken cancellationToken)
                    => nonconformanceService.CloseAsync(id, request.Comment, cancellationToken))
            .WithSummary("Close a dispositioned nonconformance; critical and major ones need a linked CAPA.");
        group.MapPost(
            "/{id:guid}/cancel",
            (Guid id, ReasonRequest body, INonconformanceService nonconformanceService, CancellationToken cancellationToken)
                => nonconformanceService.CancelAsync(id, body.Reason, cancellationToken));
    }

    private static void MapCorrectiveActions(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                CorrectiveActionStatus? status,
                bool? openOnly,
                bool? overdueOnly,
                string? owner,
                ICorrectiveActionService correctiveActionService,
                CancellationToken cancellationToken)
            => correctiveActionService.ListAsync(
                pageQuery.ToRequest(),
                new CapaFilter(status, openOnly ?? false, overdueOnly ?? false, owner),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.GetAsync(id, cancellationToken));
        group.MapPost(
            "",
            (CreateCapaRequest request, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.CreateAsync(request, cancellationToken));
        group.MapPut(
            "/{id:guid}",
            (Guid id, UpdateCapaRequest request, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.UpdateAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/root-causes",
            (Guid id, RootCauseRequest request, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.AddRootCauseAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/root-causes/{rootCauseId:guid}/confirm",
            (
                Guid id,
                Guid rootCauseId,
                ConfirmRootCauseRequest request,
                ICorrectiveActionService correctiveActionService,
                CancellationToken cancellationToken)
            => correctiveActionService.ConfirmRootCauseAsync(id, rootCauseId, request.IsConfirmed, cancellationToken));
        group.MapDelete(
            "/{id:guid}/root-causes/{rootCauseId:guid}",
            (Guid id, Guid rootCauseId, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.RemoveRootCauseAsync(id, rootCauseId, cancellationToken));
        group.MapPost(
            "/{id:guid}/actions",
            (Guid id, CapaActionRequest request, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.AddActionAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/actions/{actionId:guid}/complete",
            (
                Guid id,
                Guid actionId,
                CapaActionResultRequest request,
                ICorrectiveActionService correctiveActionService,
                CancellationToken cancellationToken)
            => correctiveActionService.CompleteActionAsync(id, actionId, request.Result, cancellationToken));
        group.MapPost(
            "/{id:guid}/actions/{actionId:guid}/cancel",
            (
                Guid id,
                Guid actionId,
                CapaActionResultRequest request,
                ICorrectiveActionService correctiveActionService,
                CancellationToken cancellationToken)
            => correctiveActionService.CancelActionAsync(id, actionId, request.Result, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/start-actions",
                (Guid id, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                    => correctiveActionService.StartActionsAsync(id, cancellationToken))
            .WithSummary("D4 → D5: needs the problem statement and a confirmed root cause.");
        group
            .MapPost(
                "/{id:guid}/request-verification",
                (Guid id, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                    => correctiveActionService.RequestVerificationAsync(id, cancellationToken))
            .WithSummary("D6 → D8: every action done; waits for the effectiveness check.");
        group
            .MapPost(
                "/{id:guid}/verify",
                (Guid id, VerifyCapaRequest request, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                    => correctiveActionService.VerifyAsync(id, request, cancellationToken))
            .WithSummary("Effectiveness check by someone other than the owner; effective closes the CAPA.");
        group.MapPost(
            "/{id:guid}/cancel",
            (Guid id, ReasonRequest body, ICorrectiveActionService correctiveActionService, CancellationToken cancellationToken)
                => correctiveActionService.CancelAsync(id, body.Reason, cancellationToken));
    }

    private static void MapAnalysis(RouteGroupBuilder group)
    {
        group.MapGet(
            "/spc/characteristics",
            (string? search, ISpcService spcService, CancellationToken cancellationToken)
                => spcService.CharacteristicsAsync(search, cancellationToken));
        group
            .MapGet(
                "/spc",
                (
                    Guid? inspectionCharacteristicId,
                    Guid? qualityCheckpointId,
                    int? subgroupSize,
                    DateTimeOffset? fromUtc,
                    DateTimeOffset? toUtc,
                    int? maximumValues,
                    ISpcService spcService,
                    CancellationToken cancellationToken)
                => spcService.AnalyseAsync(
                    new SpcRequest(
                        inspectionCharacteristicId,
                        qualityCheckpointId,
                        subgroupSize ?? 1,
                        fromUtc,
                        toUtc,
                        maximumValues ?? 500),
                    cancellationToken))
            .WithSummary("Control charts (I-MR, X̄-R, X̄-S or p), run-rule violations and capability (Cp, Cpk, Pp, Ppk) of a characteristic.");
        group.MapGet(
            "/dashboard",
            (int? periodDays, IQualityDashboardService dashboardService, CancellationToken cancellationToken)
                => dashboardService.GetAsync(periodDays ?? 30, cancellationToken));
    }
}
