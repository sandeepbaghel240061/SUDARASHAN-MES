using MES.Automotive;
using MES.Domain.Automotive;
using MES.Domain.Electronics;
using MES.Domain.Pharmaceutical;
using MES.Electronics;
using MES.Pharmaceutical;

namespace MES.API.Endpoints;

/// <summary>Industry packages: automotive (FMEA, PPAP), pharmaceutical (batch review, signatures), electronics (MSL, solder paste).</summary>
internal static class IndustryEndpoints
{
    public static RouteGroupBuilder MapIndustryEndpoints(this RouteGroupBuilder api)
    {
        MapAutomotive(api.MapGroup("/automotive"));
        MapPharmaceutical(api.MapGroup("/pharmaceutical"));
        MapElectronics(api.MapGroup("/electronics"));
        return api;
    }

    // ---- automotive -----------------------------------------------------------------------------

    private static void MapAutomotive(RouteGroupBuilder automotive)
    {
        var fmea = automotive.MapGroup("/fmea").WithTags("Automotive: FMEA");
        fmea.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, FmeaType? type, FmeaStatus? status, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.ListAsync(pageQuery.ToRequest(), type, status, cancellationToken));
        fmea.MapGet(
            "/{id:guid}",
            (Guid id, IFmeaService fmeaService, CancellationToken cancellationToken) => fmeaService.GetAsync(id, cancellationToken));
        fmea.MapPost(
            "",
            async (FmeaStudyRequest request, IFmeaService fmeaService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await fmeaService.CreateAsync(request, cancellationToken)));
        fmea.MapPut(
            "/{id:guid}",
            (Guid id, FmeaHeaderRequest request, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.UpdateHeaderAsync(id, request, cancellationToken));
        fmea.MapPost(
            "/{id:guid}/lines",
            (Guid id, FmeaLineRequest request, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.AddLineAsync(id, request, cancellationToken));
        fmea.MapPut(
            "/{id:guid}/lines/{lineId:guid}",
            (Guid id, Guid lineId, FmeaLineRequest request, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.UpdateLineAsync(id, lineId, request, cancellationToken));
        fmea.MapDelete(
            "/{id:guid}/lines/{lineId:guid}",
            (Guid id, Guid lineId, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.RemoveLineAsync(id, lineId, cancellationToken));
        fmea.MapPost(
            "/{id:guid}/lines/{lineId:guid}/plan-action",
            (Guid id, Guid lineId, FmeaPlanActionRequest request, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.PlanActionAsync(id, lineId, request, cancellationToken));
        fmea.MapPost(
            "/{id:guid}/lines/{lineId:guid}/complete-action",
            (Guid id, Guid lineId, FmeaCompleteActionRequest request, IFmeaService fmeaService, CancellationToken cancellationToken)
                => fmeaService.CompleteActionAsync(id, lineId, request, cancellationToken));
        fmea.MapPost(
            "/{id:guid}/release",
            (Guid id, IFmeaService fmeaService, CancellationToken cancellationToken) => fmeaService.ReleaseAsync(id, cancellationToken))
            .WithSummary("Release the study. Every high-priority line needs an action first.");
        fmea.MapPost(
            "/{id:guid}/obsolete",
            (Guid id, IFmeaService fmeaService, CancellationToken cancellationToken) => fmeaService.MakeObsoleteAsync(id, cancellationToken));

        var ppap = automotive.MapGroup("/ppap").WithTags("Automotive: PPAP");
        ppap.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, PpapStatus? status, Guid? productId, IPpapService ppapService, CancellationToken cancellationToken)
                => ppapService.ListAsync(pageQuery.ToRequest(), new PpapFilter(status, productId), cancellationToken));
        ppap.MapGet(
            "/{id:guid}",
            (Guid id, IPpapService ppapService, CancellationToken cancellationToken) => ppapService.GetAsync(id, cancellationToken));
        ppap.MapPost(
            "",
            async (PpapSubmissionRequest request, IPpapService ppapService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await ppapService.CreateAsync(request, cancellationToken)));
        ppap.MapPut(
            "/{id:guid}/elements/{elementType}",
            (Guid id, PpapElementType elementType, PpapElementRequest request, IPpapService ppapService, CancellationToken cancellationToken)
                => ppapService.RecordElementAsync(id, elementType, request, cancellationToken));
        ppap.MapPost(
            "/{id:guid}/submit",
            (Guid id, IPpapService ppapService, CancellationToken cancellationToken) => ppapService.SubmitAsync(id, cancellationToken));
        ppap.MapPost(
            "/{id:guid}/decide",
            (Guid id, PpapDecisionRequest request, IPpapService ppapService, CancellationToken cancellationToken)
                => ppapService.DecideAsync(id, request, cancellationToken))
            .WithSummary("Record the customer's decision. The person who submitted cannot decide.");
        ppap.MapGet(
            "/may-ship/{productId:guid}",
            async (Guid productId, IPpapService ppapService, CancellationToken cancellationToken)
                => new { productId, mayShip = await ppapService.MayShipAsync(productId, cancellationToken) })
            .WithSummary("Whether an approved (or unexpired interim approved) PPAP exists for the product.");
    }

    // ---- pharmaceutical -------------------------------------------------------------------------

    private static void MapPharmaceutical(RouteGroupBuilder pharmaceutical)
    {
        var reviews = pharmaceutical.MapGroup("/batch-reviews").WithTags("Pharmaceutical: batch review");
        reviews.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, BatchReviewStatus? status, Guid? productionOrderId, IBatchReviewService reviewService, CancellationToken cancellationToken)
                => reviewService.ListAsync(pageQuery.ToRequest(), new BatchReviewFilter(status, productionOrderId), cancellationToken));
        reviews.MapGet(
            "/{id:guid}",
            (Guid id, IBatchReviewService reviewService, CancellationToken cancellationToken) => reviewService.GetAsync(id, cancellationToken));
        reviews.MapPost(
            "",
            async (OpenBatchReviewRequest request, IBatchReviewService reviewService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await reviewService.OpenAsync(request, cancellationToken)))
            .WithSummary("Open the review of a completed order: checklist plus every open nonconformance and undecided inspection lot.");
        reviews.MapPost(
            "/{id:guid}/refresh",
            (Guid id, IBatchReviewService reviewService, CancellationToken cancellationToken) => reviewService.RefreshAsync(id, cancellationToken));
        reviews.MapPost(
            "/{id:guid}/items",
            (Guid id, AddReviewItemRequest request, IBatchReviewService reviewService, CancellationToken cancellationToken)
                => reviewService.AddItemAsync(id, request, cancellationToken));
        reviews.MapPost(
            "/{id:guid}/items/{itemId:guid}",
            (Guid id, Guid itemId, RecordReviewItemRequest request, IBatchReviewService reviewService, CancellationToken cancellationToken)
                => reviewService.RecordItemAsync(id, itemId, request, cancellationToken));
        reviews.MapPost(
            "/{id:guid}/complete",
            (Guid id, IBatchReviewService reviewService, CancellationToken cancellationToken) => reviewService.CompleteReviewAsync(id, cancellationToken));
        reviews.MapPost(
            "/{id:guid}/release",
            (Guid id, SignedDecisionRequest request, IBatchReviewService reviewService, CancellationToken cancellationToken)
                => reviewService.ReleaseAsync(id, request, cancellationToken))
            .WithSummary("Release the batch with an electronic signature. The password is checked again.");
        reviews.MapPost(
            "/{id:guid}/reject",
            (Guid id, SignedDecisionRequest request, IBatchReviewService reviewService, CancellationToken cancellationToken)
                => reviewService.RejectAsync(id, request, cancellationToken));
        reviews.MapGet(
            "/{id:guid}/signatures",
            (Guid id, ISignatureService signatureService, CancellationToken cancellationToken)
                => signatureService.VerifyBatchReviewAsync(id, cancellationToken))
            .WithSummary("The signatures on the review and whether they are unbroken and match the current record.");
    }

    // ---- electronics ----------------------------------------------------------------------------

    private static void MapElectronics(RouteGroupBuilder electronics)
    {
        var moisture = electronics.MapGroup("/moisture-items").WithTags("Electronics: moisture sensitive components");
        moisture.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, MoistureItemStatus? status, bool? atRisk, decimal? atRiskHours, IMoistureSensitiveService moistureService, CancellationToken cancellationToken)
                => moistureService.ListAsync(pageQuery.ToRequest(), new MoistureItemFilter(status, atRisk, atRiskHours ?? 8m), cancellationToken));
        moisture.MapGet(
            "/{id:guid}",
            (Guid id, IMoistureSensitiveService moistureService, CancellationToken cancellationToken) => moistureService.GetAsync(id, cancellationToken));
        moisture.MapGet(
            "/check/{code}",
            (string code, IMoistureSensitiveService moistureService, CancellationToken cancellationToken) => moistureService.CheckAsync(code, cancellationToken))
            .WithSummary("Whether the package may be placed on a board now.");
        moisture.MapPost(
            "",
            async (MoistureItemRequest request, IMoistureSensitiveService moistureService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await moistureService.RegisterAsync(request, cancellationToken)));
        moisture.MapPost(
            "/{id:guid}/open",
            (Guid id, IMoistureSensitiveService moistureService, CancellationToken cancellationToken) => moistureService.OpenAsync(id, cancellationToken));
        moisture.MapPost(
            "/{id:guid}/store-dry",
            (Guid id, StoreDryRequest request, IMoistureSensitiveService moistureService, CancellationToken cancellationToken)
                => moistureService.StoreDryAsync(id, request, cancellationToken));
        moisture.MapPost(
            "/{id:guid}/bake",
            (Guid id, BakeRequest request, IMoistureSensitiveService moistureService, CancellationToken cancellationToken)
                => moistureService.BakeAsync(id, request, cancellationToken));
        moisture.MapPost(
            "/{id:guid}/consume",
            (Guid id, IMoistureSensitiveService moistureService, CancellationToken cancellationToken) => moistureService.ConsumeAsync(id, cancellationToken));
        moisture.MapPost(
            "/{id:guid}/scrap",
            (Guid id, ScrapRequest request, IMoistureSensitiveService moistureService, CancellationToken cancellationToken)
                => moistureService.ScrapAsync(id, request, cancellationToken));

        var paste = electronics.MapGroup("/solder-paste").WithTags("Electronics: solder paste");
        paste.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, SolderPasteStatus? status, ISolderPasteService pasteService, CancellationToken cancellationToken)
                => pasteService.ListAsync(pageQuery.ToRequest(), new SolderPasteFilter(status), cancellationToken));
        paste.MapGet(
            "/{id:guid}",
            (Guid id, ISolderPasteService pasteService, CancellationToken cancellationToken) => pasteService.GetAsync(id, cancellationToken));
        paste.MapGet(
            "/check/{code}",
            (string code, ISolderPasteService pasteService, CancellationToken cancellationToken) => pasteService.CheckAsync(code, cancellationToken))
            .WithSummary("Whether the jar may be printed with now.");
        paste.MapPost(
            "",
            async (SolderPasteRequest request, ISolderPasteService pasteService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await pasteService.RegisterAsync(request, cancellationToken)));
        paste.MapPost(
            "/{id:guid}/thaw",
            (Guid id, ISolderPasteService pasteService, CancellationToken cancellationToken) => pasteService.StartThawAsync(id, cancellationToken));
        paste.MapPost(
            "/{id:guid}/open",
            (Guid id, OpenJarRequest request, ISolderPasteService pasteService, CancellationToken cancellationToken)
                => pasteService.OpenAsync(id, request, cancellationToken));
        paste.MapPost(
            "/{id:guid}/consume",
            (Guid id, ISolderPasteService pasteService, CancellationToken cancellationToken) => pasteService.ConsumeAsync(id, cancellationToken));
        paste.MapPost(
            "/{id:guid}/discard",
            (Guid id, DiscardRequest request, ISolderPasteService pasteService, CancellationToken cancellationToken)
                => pasteService.DiscardAsync(id, request, cancellationToken));
    }
}
