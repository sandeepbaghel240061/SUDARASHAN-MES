using MES.Domain.ElectronicRecords;
using MES.ElectronicRecords;

namespace MES.API.Endpoints;

/// <summary>Electronic manufacturing records: designs, signature definitions, reports, sign-off and exceptions.</summary>
internal static class ElectronicRecordEndpoints
{
    public static RouteGroupBuilder MapElectronicRecordEndpoints(this RouteGroupBuilder api)
    {
        var emr = api.MapGroup("/electronic-records");
        MapDefinitions(emr.MapGroup("/definitions").WithTags("EMR: definitions"));
        MapSignatureDefinitions(emr.MapGroup("/signature-definitions").WithTags("EMR: signature definitions"));
        MapReports(emr.MapGroup("/reports").WithTags("EMR: reports"));
        return api;
    }

    private static void MapDefinitions(RouteGroupBuilder definitions)
    {
        definitions.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.ListAsync(pageQuery.ToRequest(), cancellationToken));
        definitions.MapGet(
            "/{id:guid}",
            (Guid id, IEmrDefinitionService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        definitions.MapPost(
            "",
            async (EmrDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.CreateAsync(request, cancellationToken)));
        definitions.MapPut(
            "/{id:guid}",
            (Guid id, EmrDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.UpdateAsync(id, request, cancellationToken))
            .WithSummary("Change the header of a definition. Refused once a report exists.");
        definitions.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.SetActiveAsync(id, request.Active, cancellationToken));
        definitions.MapPost(
            "/{id:guid}/records",
            (Guid id, EmrRecordDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.AddRecordAsync(id, request, cancellationToken));
        definitions.MapPut(
            "/{id:guid}/records/{recordId:guid}",
            (Guid id, Guid recordId, EmrRecordDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.UpdateRecordAsync(id, recordId, request, cancellationToken));
        definitions.MapDelete(
            "/{id:guid}/records/{recordId:guid}",
            (Guid id, Guid recordId, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.RemoveRecordAsync(id, recordId, cancellationToken));
        definitions.MapPost(
            "/{id:guid}/records/{recordId:guid}/fields",
            (Guid id, Guid recordId, EmrFieldDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.AddFieldAsync(id, recordId, request, cancellationToken));
        definitions.MapPut(
            "/{id:guid}/records/{recordId:guid}/fields/{fieldId:guid}",
            (Guid id, Guid recordId, Guid fieldId, EmrFieldDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.UpdateFieldAsync(id, recordId, fieldId, request, cancellationToken));
        definitions.MapDelete(
            "/{id:guid}/records/{recordId:guid}/fields/{fieldId:guid}",
            (Guid id, Guid recordId, Guid fieldId, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.RemoveFieldAsync(id, recordId, fieldId, cancellationToken));
    }

    private static void MapSignatureDefinitions(RouteGroupBuilder signatureDefinitions)
    {
        signatureDefinitions.MapGet(
            "",
            (IEmrDefinitionService service, CancellationToken cancellationToken) => service.ListSignatureDefinitionsAsync(cancellationToken));
        signatureDefinitions.MapPost(
            "",
            async (SignatureDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.CreateSignatureDefinitionAsync(request, cancellationToken)));
        signatureDefinitions.MapPut(
            "/{id:guid}",
            (Guid id, SignatureDefinitionRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.UpdateSignatureDefinitionAsync(id, request, cancellationToken));
        signatureDefinitions.MapPost(
            "/{id:guid}/steps",
            (Guid id, SignatureStepRequest request, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.AddSignatureStepAsync(id, request, cancellationToken));
        signatureDefinitions.MapDelete(
            "/{id:guid}/steps/{stepId:guid}",
            (Guid id, Guid stepId, IEmrDefinitionService service, CancellationToken cancellationToken)
                => service.RemoveSignatureStepAsync(id, stepId, cancellationToken));
    }

    private static void MapReports(RouteGroupBuilder reports)
    {
        reports.MapGet(
            "",
            (
                [AsParameters] PageQuery pageQuery,
                EmrHeaderStatus? status,
                string? definitionCode,
                Guid? productionOrderId,
                IEmrReportService service,
                CancellationToken cancellationToken)
                => service.ListAsync(pageQuery.ToRequest(), new EmrReportFilter(status, definitionCode, productionOrderId), cancellationToken));
        reports.MapGet(
            "/sign-off",
            (bool? onlyMine, IEmrReportService service, CancellationToken cancellationToken)
                => service.SignOffListAsync(onlyMine ?? false, cancellationToken))
            .WithSummary("Signatures that are waiting; onlyMine limits them to the roles of the signed-in user.");
        reports.MapGet(
            "/exceptions",
            (IEmrReportService service, CancellationToken cancellationToken) => service.ExceptionsAsync(cancellationToken));
        reports.MapGet(
            "/{id:guid}",
            (Guid id, IEmrReportService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        reports.MapGet(
            "/{id:guid}/preview",
            async (Guid id, IEmrReportService service, CancellationToken cancellationToken)
                => Results.Content(await service.PreviewHtmlAsync(id, cancellationToken), "text/html"));
        reports.MapGet(
            "/{id:guid}/gate",
            (Guid id, IEmrReportService service, CancellationToken cancellationToken) => service.ProductionGateAsync(id, cancellationToken))
            .WithSummary("Whether production may continue: false while an inline signature is open.");
        reports.MapGet(
            "/{id:guid}/verify",
            (Guid id, IEmrReportService service, CancellationToken cancellationToken) => service.VerifyAsync(id, cancellationToken));
        reports.MapPost(
            "",
            async (OpenEmrReportRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.OpenAsync(request, cancellationToken)));
        reports.MapPost(
            "/{id:guid}/records",
            (Guid id, SaveEmrRecordRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.SaveRecordAsync(id, request, cancellationToken))
            .WithSummary("Save a record. A record that is only kept for exceptions is skipped unless isException is true.");
        reports.MapPost(
            "/{id:guid}/records/{recordId:guid}/correct-value",
            (Guid id, Guid recordId, CorrectEmrValueRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.CorrectValueAsync(id, recordId, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/records/{recordId:guid}/cancel",
            (Guid id, Guid recordId, EmrReasonRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.CancelRecordAsync(id, recordId, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/records/{recordId:guid}/reactivate",
            (Guid id, Guid recordId, EmrReasonRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.ReactivateRecordAsync(id, recordId, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/records/{recordId:guid}/signatures",
            (Guid id, Guid recordId, RequestEmrSignatureRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.RequestSignatureAsync(id, recordId, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/records/{recordId:guid}/signatures/{signatureId:guid}/sign",
            (Guid id, Guid recordId, Guid signatureId, SignEmrRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.SignAsync(id, recordId, signatureId, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/records/{recordId:guid}/signatures/{signatureId:guid}/cancel",
            (Guid id, Guid recordId, Guid signatureId, EmrReasonRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.CancelSignatureAsync(id, recordId, signatureId, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/annotations",
            (Guid id, EmrAnnotationRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.AnnotateAsync(id, request, cancellationToken));
        reports.MapPost(
            "/{id:guid}/status",
            (Guid id, ChangeEmrStatusRequest request, IEmrReportService service, CancellationToken cancellationToken)
                => service.ChangeStatusAsync(id, request, cancellationToken));
    }
}
