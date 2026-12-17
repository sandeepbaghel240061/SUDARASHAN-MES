using System.Text;
using MES.Application.MasterData;
using MES.Domain.MasterData;

namespace MES.API.Endpoints;

public sealed record StatusRequest<T>(T Status) where T : struct, Enum;

internal static class MasterDataEndpoints
{
    public static RouteGroupBuilder MapMasterDataEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/master-data").WithTags("Master data");

        // Units of measure
        group.MapGet(
            "/units",
            (
                [AsParameters] PageQuery pageQuery,
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.ListAsync(pageQuery.ToRequest(), cancellationToken));
        group.MapPost(
            "/units",
            (
                UomRequest uomRequest,
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.CreateAsync(uomRequest, cancellationToken));
        group.MapPut(
            "/units/{id:guid}",
            (
                Guid id,
                UomRequest uomRequest,
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.UpdateAsync(id, uomRequest, cancellationToken));
        group.MapPost(
            "/units/{id:guid}/activate",
            (
                Guid id,
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.SetActiveAsync(id, true, cancellationToken));
        group.MapPost(
            "/units/{id:guid}/deactivate",
            (
                Guid id,
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.SetActiveAsync(id, false, cancellationToken));
        group.MapDelete(
            "/units/{id:guid}",
            async (Guid id, IUomService uomService, CancellationToken cancellationToken) => {
            await uomService.DeleteAsync(id, cancellationToken);
            return TypedResults.NoContent();
        });
        group.MapGet(
            "/unit-conversions",
            (
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.ListConversionsAsync(cancellationToken));
        group.MapPost(
            "/unit-conversions",
            (
                UomConversionRequest uomConversionRequest,
                IUomService uomService,
                CancellationToken cancellationToken) => uomService.CreateConversionAsync(
                    uomConversionRequest,
                    cancellationToken));
        group.MapDelete(
            "/unit-conversions/{id:guid}",
            async (Guid id, IUomService uomService, CancellationToken cancellationToken) => {
            await uomService.DeleteConversionAsync(id, cancellationToken);
            return TypedResults.NoContent();
        });
        group
            .MapGet(
                "/units/convert",
                (
                    decimal quantity,
                    string from,
                    string to,
                    IUomService uomService,
                    CancellationToken cancellationToken) => uomService.ConvertAsync(
                        quantity,
                        from,
                        to,
                        cancellationToken))
            .WithSummary("Convert a quantity between units, chaining conversions where needed (e.g. MG → G → KG).");

        // Product families
        group.MapGet(
            "/product-families",
            (
                [AsParameters] PageQuery pageQuery,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.ListFamiliesAsync(
                    pageQuery.ToRequest(),
                    cancellationToken));
        group.MapPost(
            "/product-families",
            (
                ProductFamilyRequest productFamilyRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveFamilyAsync(
                    null,
                    productFamilyRequest,
                    cancellationToken));
        group.MapPut(
            "/product-families/{id:guid}",
            (
                Guid id,
                ProductFamilyRequest productFamilyRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveFamilyAsync(
                    id,
                    productFamilyRequest,
                    cancellationToken));
        group.MapPost(
            "/product-families/{id:guid}/active",
            async (
                Guid id,
                ActiveRequest activeRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => {
            await referenceDataService.SetFamilyActiveAsync(id, activeRequest.Active, cancellationToken);
            return TypedResults.NoContent();
        });

        // Suppliers and customers
        foreach (var (route, kind) in new[]
        {
            ("suppliers", PartnerKind.Supplier),
            ("customers", PartnerKind.Customer)
        })
        {
            group.MapGet(
                $"/{route}",
                (
                    [AsParameters] PageQuery pageQuery,
                    IReferenceDataService referenceDataService,
                    CancellationToken cancellationToken) => referenceDataService.ListPartnersAsync(
                        kind,
                        pageQuery.ToRequest(),
                        cancellationToken));
            group.MapPost(
                $"/{route}",
                (
                    PartnerRequest partnerRequest,
                    IReferenceDataService referenceDataService,
                    CancellationToken cancellationToken) => referenceDataService.SavePartnerAsync(
                        kind,
                        null,
                        partnerRequest,
                        cancellationToken));
            group.MapPut(
                $"/{route}/{{id:guid}}",
                (
                    Guid id,
                    PartnerRequest partnerRequest,
                    IReferenceDataService referenceDataService,
                    CancellationToken cancellationToken) => referenceDataService.SavePartnerAsync(
                        kind,
                        id,
                        partnerRequest,
                        cancellationToken));
            group.MapPost(
                $"/{route}/{{id:guid}}/active",
                async (
                    Guid id,
                    ActiveRequest activeRequest,
                    IReferenceDataService referenceDataService,
                    CancellationToken cancellationToken) => {
                await referenceDataService.SetPartnerActiveAsync(kind, id, activeRequest.Active, cancellationToken);
                return TypedResults.NoContent();
            });
        }
        group.MapPost(
            "/suppliers/{id:guid}/approval",
            (
                Guid id,
                StatusRequest<SupplierApprovalStatus> request,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SetSupplierApprovalAsync(
                    id,
                    request.Status,
                    cancellationToken));

        // Operators
        group.MapGet(
            "/operators",
            (
                [AsParameters] PageQuery pageQuery,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.ListOperatorsAsync(
                    pageQuery.ToRequest(),
                    cancellationToken));
        group.MapPost(
            "/operators",
            (
                OperatorRequest operatorRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveOperatorAsync(
                    null,
                    operatorRequest,
                    cancellationToken));
        group.MapPut(
            "/operators/{id:guid}",
            (
                Guid id,
                OperatorRequest operatorRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveOperatorAsync(
                    id,
                    operatorRequest,
                    cancellationToken));
        group.MapPost(
            "/operators/{id:guid}/active",
            async (
                Guid id,
                ActiveRequest activeRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => {
            await referenceDataService.SetOperatorActiveAsync(id, activeRequest.Active, cancellationToken);
            return TypedResults.NoContent();
        });

        // Tools
        group.MapGet(
            "/tools",
            (
                [AsParameters] PageQuery pageQuery,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.ListToolsAsync(
                    pageQuery.ToRequest(),
                    cancellationToken));
        group.MapPost(
            "/tools",
            (
                ToolRequest toolRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveToolAsync(
                    null,
                    toolRequest,
                    cancellationToken));
        group.MapPut(
            "/tools/{id:guid}",
            (
                Guid id,
                ToolRequest toolRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveToolAsync(
                    id,
                    toolRequest,
                    cancellationToken));
        group.MapPost(
            "/tools/{id:guid}/status",
            (
                Guid id,
                StatusRequest<ToolStatus> request,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SetToolStatusAsync(
                    id,
                    request.Status,
                    cancellationToken));

        // Operation definitions
        group.MapGet(
            "/operations",
            (
                [AsParameters] PageQuery pageQuery,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.ListOperationsAsync(
                    pageQuery.ToRequest(),
                    cancellationToken));
        group.MapPost(
            "/operations",
            (
                OperationRequest operationRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveOperationAsync(
                    null,
                    operationRequest,
                    cancellationToken));
        group.MapPut(
            "/operations/{id:guid}",
            (
                Guid id,
                OperationRequest operationRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => referenceDataService.SaveOperationAsync(
                    id,
                    operationRequest,
                    cancellationToken));
        group.MapPost(
            "/operations/{id:guid}/active",
            async (
                Guid id,
                ActiveRequest activeRequest,
                IReferenceDataService referenceDataService,
                CancellationToken cancellationToken) => {
            await referenceDataService.SetOperationActiveAsync(id, activeRequest.Active, cancellationToken);
            return TypedResults.NoContent();
        });

        // Materials
        group.MapGet(
            "/materials",
            (
                [AsParameters] PageQuery pageQuery,
                MaterialType? type,
                MaterialStatus? status,
                IMaterialService materialService,
                CancellationToken cancellationToken) => materialService.ListAsync(
                    pageQuery.ToRequest(),
                    type,
                    status,
                    cancellationToken));
        group.MapGet(
            "/materials/{id:guid}",
            (
                Guid id,
                IMaterialService materialService,
                CancellationToken cancellationToken) => materialService.GetAsync(id, cancellationToken));
        group.MapPost(
            "/materials",
            (
                MaterialRequest materialRequest,
                IMaterialService materialService,
                CancellationToken cancellationToken) => materialService.CreateAsync(
                    materialRequest,
                    cancellationToken));
        group.MapPut(
            "/materials/{id:guid}",
            (
                Guid id,
                MaterialRequest materialRequest,
                IMaterialService materialService,
                CancellationToken cancellationToken) => materialService.UpdateAsync(
                    id,
                    materialRequest,
                    cancellationToken));
        group
            .MapPost(
                "/materials/{id:guid}/status",
                (
                    Guid id,
                    StatusRequest<MaterialStatus> request,
                    IMaterialService materialService,
                    CancellationToken cancellationToken) => materialService.ChangeStatusAsync(
                        id,
                        request.Status,
                        cancellationToken))
            .WithSummary("Lifecycle: Draft → Active → Blocked/Obsolete. Activation requires masterdata.approve.");
        group.MapGet(
            "/materials/export",
            async (IMaterialService materialService, CancellationToken cancellationToken) =>
            TypedResults.File(
                Encoding.UTF8.GetBytes(await materialService.ExportCsvAsync(cancellationToken)),
                "text/csv",
                $"materials-{DateTime.UtcNow:yyyyMMdd}.csv"));
        group
            .MapPost(
                "/materials/import",
                async (HttpRequest request, IMaterialService materialService, CancellationToken cancellationToken) =>
            {
                using var reader = new StreamReader(request.Body, Encoding.UTF8);
                var csv = await reader.ReadToEndAsync(cancellationToken);
                var result = await materialService.ImportCsvAsync(csv, cancellationToken);
                return result.Succeeded ? Results.Ok(result) : Results.UnprocessableEntity(result);
            })
            .Accepts<string>("text/csv")
            .WithSummary("All-or-nothing CSV import (send the file as the text/csv body). Columns: " + string.Join(
                ", ",
                new[]
                {
                    "Code",
                    "Name",
                    "Description",
                    "Type",
                    "BaseUom",
                    "ProductFamily",
                    "LotControlled",
                    "SerialControlled",
                    "ShelfLifeDays",
                    "ErpReference"
                }));

        // Products, revisions and variants
        group.MapGet(
            "/products",
            (
                [AsParameters] PageQuery pageQuery,
                Guid? familyId,
                IProductService productService,
                CancellationToken cancellationToken) => productService.ListAsync(
                    pageQuery.ToRequest(),
                    familyId,
                    cancellationToken));
        group.MapGet(
            "/products/{id:guid}",
            (
                Guid id,
                IProductService productService,
                CancellationToken cancellationToken) => productService.GetAsync(id, cancellationToken));
        group.MapPost(
            "/products",
            (
                ProductRequest productRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.CreateAsync(productRequest, cancellationToken));
        group.MapPut(
            "/products/{id:guid}",
            (
                Guid id,
                ProductRequest productRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.UpdateAsync(
                    id,
                    productRequest,
                    cancellationToken));
        group.MapPost(
            "/products/{id:guid}/active",
            (
                Guid id,
                ActiveRequest activeRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.SetActiveAsync(
                    id,
                    activeRequest.Active,
                    cancellationToken));
        group.MapPost(
            "/products/{id:guid}/revisions",
            (
                Guid id,
                RevisionRequest revisionRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.AddRevisionAsync(
                    id,
                    revisionRequest,
                    cancellationToken));
        group.MapPut(
            "/products/{id:guid}/revisions/{revisionId:guid}",
            (
                Guid id,
                Guid revisionId,
                RevisionRequest revisionRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.EditRevisionAsync(
                    id,
                    revisionId,
                    revisionRequest,
                    cancellationToken));
        group.MapPost(
            "/products/{id:guid}/revisions/{revisionId:guid}/submit",
            (
                Guid id,
                Guid revisionId,
                IProductService productService,
                CancellationToken cancellationToken) => productService.SubmitRevisionAsync(
                    id,
                    revisionId,
                    cancellationToken));
        group
            .MapPost(
                "/products/{id:guid}/revisions/{revisionId:guid}/approve",
                (
                    Guid id,
                    Guid revisionId,
                    ReviewRequest reviewRequest,
                    IProductService productService,
                    CancellationToken cancellationToken) => productService.ApproveRevisionAsync(
                        id,
                        revisionId,
                        reviewRequest,
                        cancellationToken))
            .WithSummary(
                "Release a revision that is In review. Requires masterdata.approve and a different person than the submitter.");
        group.MapPost(
            "/products/{id:guid}/revisions/{revisionId:guid}/reject",
            (
                Guid id,
                Guid revisionId,
                ReviewRequest reviewRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.RejectRevisionAsync(
                    id,
                    revisionId,
                    reviewRequest,
                    cancellationToken));
        group.MapPost(
            "/products/{id:guid}/revisions/{revisionId:guid}/obsolete",
            (
                Guid id,
                Guid revisionId,
                IProductService productService,
                CancellationToken cancellationToken) => productService.ObsoleteRevisionAsync(
                    id,
                    revisionId,
                    cancellationToken));
        group.MapPost(
            "/products/{id:guid}/variants",
            (
                Guid id,
                VariantRequest variantRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.AddVariantAsync(
                    id,
                    variantRequest,
                    cancellationToken));
        group.MapPut(
            "/products/{id:guid}/variants/{variantId:guid}",
            (
                Guid id,
                Guid variantId,
                VariantRequest variantRequest,
                IProductService productService,
                CancellationToken cancellationToken) => productService.UpdateVariantAsync(
                    id,
                    variantId,
                    variantRequest,
                    cancellationToken));
        group.MapDelete(
            "/products/{id:guid}/variants/{variantId:guid}",
            (
                Guid id,
                Guid variantId,
                IProductService productService,
                CancellationToken cancellationToken) => productService.RemoveVariantAsync(
                    id,
                    variantId,
                    cancellationToken));
        return api;
    }
}
