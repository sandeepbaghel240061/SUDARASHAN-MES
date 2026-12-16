using System.Text;
using MES.Application.MasterData;
using MES.Domain.MasterData;

namespace MES.API.Endpoints;

public sealed record StatusRequest<T>(T Status) where T : struct, Enum;

internal static class MasterDataEndpoints
{
    public static RouteGroupBuilder MapMasterDataEndpoints(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/master-data").WithTags("Master data");

        // Units of measure
        g.MapGet("/units", ([AsParameters] PageQuery p, IUomService s, CancellationToken ct) => s.ListAsync(p.ToRequest(), ct));
        g.MapPost("/units", (UomRequest r, IUomService s, CancellationToken ct) => s.CreateAsync(r, ct));
        g.MapPut("/units/{id:guid}", (Guid id, UomRequest r, IUomService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        g.MapPost("/units/{id:guid}/activate", (Guid id, IUomService s, CancellationToken ct) => s.SetActiveAsync(id, true, ct));
        g.MapPost("/units/{id:guid}/deactivate", (Guid id, IUomService s, CancellationToken ct) => s.SetActiveAsync(id, false, ct));
        g.MapDelete("/units/{id:guid}", async (Guid id, IUomService s, CancellationToken ct) => { await s.DeleteAsync(id, ct); return TypedResults.NoContent(); });
        g.MapGet("/unit-conversions", (IUomService s, CancellationToken ct) => s.ListConversionsAsync(ct));
        g.MapPost("/unit-conversions", (UomConversionRequest r, IUomService s, CancellationToken ct) => s.CreateConversionAsync(r, ct));
        g.MapDelete("/unit-conversions/{id:guid}", async (Guid id, IUomService s, CancellationToken ct) => { await s.DeleteConversionAsync(id, ct); return TypedResults.NoContent(); });
        g.MapGet("/units/convert", (decimal quantity, string from, string to, IUomService s, CancellationToken ct) => s.ConvertAsync(quantity, from, to, ct))
            .WithSummary("Convert a quantity between units, chaining conversions where needed (e.g. MG → G → KG).");

        // Product families
        g.MapGet("/product-families", ([AsParameters] PageQuery p, IReferenceDataService s, CancellationToken ct) => s.ListFamiliesAsync(p.ToRequest(), ct));
        g.MapPost("/product-families", (ProductFamilyRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveFamilyAsync(null, r, ct));
        g.MapPut("/product-families/{id:guid}", (Guid id, ProductFamilyRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveFamilyAsync(id, r, ct));
        g.MapPost("/product-families/{id:guid}/active", async (Guid id, ActiveRequest r, IReferenceDataService s, CancellationToken ct) => { await s.SetFamilyActiveAsync(id, r.Active, ct); return TypedResults.NoContent(); });

        // Suppliers and customers
        foreach (var (route, kind) in new[] { ("suppliers", PartnerKind.Supplier), ("customers", PartnerKind.Customer) })
        {
            g.MapGet($"/{route}", ([AsParameters] PageQuery p, IReferenceDataService s, CancellationToken ct) => s.ListPartnersAsync(kind, p.ToRequest(), ct));
            g.MapPost($"/{route}", (PartnerRequest r, IReferenceDataService s, CancellationToken ct) => s.SavePartnerAsync(kind, null, r, ct));
            g.MapPut($"/{route}/{{id:guid}}", (Guid id, PartnerRequest r, IReferenceDataService s, CancellationToken ct) => s.SavePartnerAsync(kind, id, r, ct));
            g.MapPost($"/{route}/{{id:guid}}/active", async (Guid id, ActiveRequest r, IReferenceDataService s, CancellationToken ct) => { await s.SetPartnerActiveAsync(kind, id, r.Active, ct); return TypedResults.NoContent(); });
        }
        g.MapPost("/suppliers/{id:guid}/approval", (Guid id, StatusRequest<SupplierApprovalStatus> r, IReferenceDataService s, CancellationToken ct) => s.SetSupplierApprovalAsync(id, r.Status, ct));

        // Operators
        g.MapGet("/operators", ([AsParameters] PageQuery p, IReferenceDataService s, CancellationToken ct) => s.ListOperatorsAsync(p.ToRequest(), ct));
        g.MapPost("/operators", (OperatorRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveOperatorAsync(null, r, ct));
        g.MapPut("/operators/{id:guid}", (Guid id, OperatorRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveOperatorAsync(id, r, ct));
        g.MapPost("/operators/{id:guid}/active", async (Guid id, ActiveRequest r, IReferenceDataService s, CancellationToken ct) => { await s.SetOperatorActiveAsync(id, r.Active, ct); return TypedResults.NoContent(); });

        // Tools
        g.MapGet("/tools", ([AsParameters] PageQuery p, IReferenceDataService s, CancellationToken ct) => s.ListToolsAsync(p.ToRequest(), ct));
        g.MapPost("/tools", (ToolRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveToolAsync(null, r, ct));
        g.MapPut("/tools/{id:guid}", (Guid id, ToolRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveToolAsync(id, r, ct));
        g.MapPost("/tools/{id:guid}/status", (Guid id, StatusRequest<ToolStatus> r, IReferenceDataService s, CancellationToken ct) => s.SetToolStatusAsync(id, r.Status, ct));

        // Operation definitions
        g.MapGet("/operations", ([AsParameters] PageQuery p, IReferenceDataService s, CancellationToken ct) => s.ListOperationsAsync(p.ToRequest(), ct));
        g.MapPost("/operations", (OperationRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveOperationAsync(null, r, ct));
        g.MapPut("/operations/{id:guid}", (Guid id, OperationRequest r, IReferenceDataService s, CancellationToken ct) => s.SaveOperationAsync(id, r, ct));
        g.MapPost("/operations/{id:guid}/active", async (Guid id, ActiveRequest r, IReferenceDataService s, CancellationToken ct) => { await s.SetOperationActiveAsync(id, r.Active, ct); return TypedResults.NoContent(); });

        // Materials
        g.MapGet("/materials", ([AsParameters] PageQuery p, MaterialType? type, MaterialStatus? status, IMaterialService s, CancellationToken ct) => s.ListAsync(p.ToRequest(), type, status, ct));
        g.MapGet("/materials/{id:guid}", (Guid id, IMaterialService s, CancellationToken ct) => s.GetAsync(id, ct));
        g.MapPost("/materials", (MaterialRequest r, IMaterialService s, CancellationToken ct) => s.CreateAsync(r, ct));
        g.MapPut("/materials/{id:guid}", (Guid id, MaterialRequest r, IMaterialService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        g.MapPost("/materials/{id:guid}/status", (Guid id, StatusRequest<MaterialStatus> r, IMaterialService s, CancellationToken ct) => s.ChangeStatusAsync(id, r.Status, ct))
            .WithSummary("Lifecycle: Draft → Active → Blocked/Obsolete. Activation requires masterdata.approve.");
        g.MapGet("/materials/export", async (IMaterialService s, CancellationToken ct) =>
            TypedResults.File(Encoding.UTF8.GetBytes(await s.ExportCsvAsync(ct)), "text/csv", $"materials-{DateTime.UtcNow:yyyyMMdd}.csv"));
        g.MapPost("/materials/import", async (HttpRequest request, IMaterialService s, CancellationToken ct) =>
            {
                using var reader = new StreamReader(request.Body, Encoding.UTF8);
                var csv = await reader.ReadToEndAsync(ct);
                var result = await s.ImportCsvAsync(csv, ct);
                return result.Succeeded ? Results.Ok(result) : Results.UnprocessableEntity(result);
            })
            .Accepts<string>("text/csv")
            .WithSummary("All-or-nothing CSV import (send the file as the text/csv body). Columns: " + string.Join(", ", new[] { "Code", "Name", "Description", "Type", "BaseUom", "ProductFamily", "LotControlled", "SerialControlled", "ShelfLifeDays", "ErpReference" }));

        // Products, revisions and variants
        g.MapGet("/products", ([AsParameters] PageQuery p, Guid? familyId, IProductService s, CancellationToken ct) => s.ListAsync(p.ToRequest(), familyId, ct));
        g.MapGet("/products/{id:guid}", (Guid id, IProductService s, CancellationToken ct) => s.GetAsync(id, ct));
        g.MapPost("/products", (ProductRequest r, IProductService s, CancellationToken ct) => s.CreateAsync(r, ct));
        g.MapPut("/products/{id:guid}", (Guid id, ProductRequest r, IProductService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        g.MapPost("/products/{id:guid}/active", (Guid id, ActiveRequest r, IProductService s, CancellationToken ct) => s.SetActiveAsync(id, r.Active, ct));
        g.MapPost("/products/{id:guid}/revisions", (Guid id, RevisionRequest r, IProductService s, CancellationToken ct) => s.AddRevisionAsync(id, r, ct));
        g.MapPut("/products/{id:guid}/revisions/{revisionId:guid}", (Guid id, Guid revisionId, RevisionRequest r, IProductService s, CancellationToken ct) => s.EditRevisionAsync(id, revisionId, r, ct));
        g.MapPost("/products/{id:guid}/revisions/{revisionId:guid}/submit", (Guid id, Guid revisionId, IProductService s, CancellationToken ct) => s.SubmitRevisionAsync(id, revisionId, ct));
        g.MapPost("/products/{id:guid}/revisions/{revisionId:guid}/approve", (Guid id, Guid revisionId, ReviewRequest r, IProductService s, CancellationToken ct) => s.ApproveRevisionAsync(id, revisionId, r, ct))
            .WithSummary("Release a revision that is In review. Requires masterdata.approve and a different person than the submitter.");
        g.MapPost("/products/{id:guid}/revisions/{revisionId:guid}/reject", (Guid id, Guid revisionId, ReviewRequest r, IProductService s, CancellationToken ct) => s.RejectRevisionAsync(id, revisionId, r, ct));
        g.MapPost("/products/{id:guid}/revisions/{revisionId:guid}/obsolete", (Guid id, Guid revisionId, IProductService s, CancellationToken ct) => s.ObsoleteRevisionAsync(id, revisionId, ct));
        g.MapPost("/products/{id:guid}/variants", (Guid id, VariantRequest r, IProductService s, CancellationToken ct) => s.AddVariantAsync(id, r, ct));
        g.MapPut("/products/{id:guid}/variants/{variantId:guid}", (Guid id, Guid variantId, VariantRequest r, IProductService s, CancellationToken ct) => s.UpdateVariantAsync(id, variantId, r, ct));
        g.MapDelete("/products/{id:guid}/variants/{variantId:guid}", (Guid id, Guid variantId, IProductService s, CancellationToken ct) => s.RemoveVariantAsync(id, variantId, ct));
        return api;
    }
}
