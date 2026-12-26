using MES.Domain.DocumentControl;
using MES.DocumentControl;

namespace MES.API.Endpoints;

/// <summary>Controlled documents with revisions, approval and acknowledgement.</summary>
internal static class DocumentControlEndpoints
{
    public static RouteGroupBuilder MapDocumentControlEndpoints(this RouteGroupBuilder api)
    {
        var documents = api.MapGroup("/documents").WithTags("Document control");
        documents.MapGet("", ([AsParameters] PageQuery pageQuery, DocumentCategory? category, bool? reviewOverdue, bool? includeObsolete, IDocumentControlService service, CancellationToken cancellationToken)
            => service.ListAsync(pageQuery.ToRequest(), new DocumentFilter(category, reviewOverdue, includeObsolete), cancellationToken));
        documents.MapGet("/{id:guid}", (Guid id, IDocumentControlService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        documents.MapGet("/effective/{code}", async (string code, IDocumentControlService service, CancellationToken cancellationToken) =>
                await service.GetEffectiveByCodeAsync(code, cancellationToken) is { } effective ? Results.Ok(effective) : Results.NotFound())
            .WithSummary("The effective revision of a document by its code (the SOP linked to a routing operation).");
        documents.MapPost("", async (CreateDocumentRequest request, IDocumentControlService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/v1/documents/{created.Id}", created);
        }).WithSummary("Creates the document with its first revision as draft.");
        documents.MapPost("/{id:guid}/revisions", (Guid id, NewDocumentRevisionRequest request, IDocumentControlService service, CancellationToken cancellationToken) => service.NewRevisionAsync(id, request, cancellationToken));
        documents.MapPost("/{id:guid}/revisions/{number:int}/submit", (Guid id, int number, IDocumentControlService service, CancellationToken cancellationToken) => service.SubmitAsync(id, number, cancellationToken));
        documents.MapPost("/{id:guid}/revisions/{number:int}/approve", ([Microsoft.AspNetCore.Mvc.FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] MES.Application.Abstractions.SignatureRequest? signature, Guid id, int number, IDocumentControlService service, CancellationToken cancellationToken) => service.ApproveAsync(id, number, signature, cancellationToken))
            .WithSummary("Makes the revision effective. The author cannot approve it; the previous effective revision becomes superseded.");
        documents.MapPost("/{id:guid}/revisions/{number:int}/reject", (Guid id, int number, RejectRevisionRequest request, IDocumentControlService service, CancellationToken cancellationToken) => service.RejectAsync(id, number, request, cancellationToken));
        documents.MapPost("/{id:guid}/obsolete", (Guid id, ObsoleteDocumentRequest request, IDocumentControlService service, CancellationToken cancellationToken) => service.MakeObsoleteAsync(id, request, cancellationToken));
        documents.MapPost("/{id:guid}/acknowledge", (Guid id, IDocumentControlService service, CancellationToken cancellationToken) => service.AcknowledgeAsync(id, cancellationToken))
            .WithSummary("The signed-in user confirms they read and understood the effective revision.");
        documents.MapGet("/{id:guid}/acknowledgements", (Guid id, IDocumentControlService service, CancellationToken cancellationToken) => service.ListAcknowledgementsAsync(id, cancellationToken));
        documents.MapGet("/pending-acknowledgements", (IDocumentControlService service, CancellationToken cancellationToken) => service.PendingForMeAsync(cancellationToken))
            .WithSummary("Documents that need the signed-in user's acknowledgement of the effective revision.");
        return api;
    }
}
