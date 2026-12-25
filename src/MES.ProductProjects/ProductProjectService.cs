using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.MasterData;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using MES.Domain.Production;
using MES.Domain.Serialization;
using MES.Engineering;
using MES.Production;
using MES.Serialization;
using MES.Shared.Security;
using MES.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace MES.ProductProjects;

public interface IProductProjectService
{
    Task<IReadOnlyList<ProductProjectSummaryDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Sets up the product, BOM, routing and serial scheme. Nothing is created when the product exists already.</summary>
    Task<ProductProjectDto> CreateAsync(ProductProjectRequest request, CancellationToken cancellationToken = default);

    /// <summary>Runs one order of the product through the shop floor: create, release, start, report every unit, complete.</summary>
    Task<WalkthroughResultDto> RunWalkthroughAsync(WalkthroughRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Builds a complete product project in one step by calling the normal services (so every permission, rule and
/// audit entry applies), and runs a sample order through it. It stores nothing of its own.
/// </summary>
internal sealed class ProductProjectService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IMaterialService materialService,
    IProductService productService,
    IBomService bomService,
    IRoutingService routingService,
    IProjectRevisionReleaser revisionReleaser,
    ISerializationService serializationService,
    IProductionOrderService orderService,
    IShopFloorService shopFloorService,
    IOrderMaterialService orderMaterialService) : IProductProjectService
{
    private const string DefaultPlantCode = "PUN1";
    private const string DefaultWorkCenterCode = "WC10";

    public async Task<IReadOnlyList<ProductProjectSummaryDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var products = await db.Products.AsNoTracking().Where(product => product.IsActive).OrderBy(product => product.Code).ToListAsync(cancellationToken);
        var materialIds = products.Where(product => product.MaterialId != null).Select(product => product.MaterialId!.Value).ToList();
        var materials = await db.Materials.AsNoTracking().Where(material => materialIds.Contains(material.Id)).ToDictionaryAsync(material => material.Id, cancellationToken);
        var schemes = await db.SerialNumberSchemes.AsNoTracking().Where(scheme => materialIds.Contains(scheme.MaterialId)).ToListAsync(cancellationToken);
        var productIdsWithBom = await db.Boms.AsNoTracking().Where(bom => bom.IsActive).Select(bom => bom.ProductId).Distinct().ToListAsync(cancellationToken);
        var productIdsWithRouting = await db.Routings.AsNoTracking().Where(routing => routing.IsActive).Select(routing => routing.ProductId).Distinct().ToListAsync(cancellationToken);
        var summaries = new List<ProductProjectSummaryDto>();
        foreach (var product in products)
        {
            var isSerialized = product.MaterialId is { } materialId && materials.TryGetValue(materialId, out var material) && material.IsSerialControlled;
            string? example = null;
            if (isSerialized)
            {
                var scheme = schemes.FirstOrDefault(candidate => candidate.MaterialId == product.MaterialId);
                example = scheme is null ? null : (await serializationService.GetSchemeAsync(scheme.MaterialId, cancellationToken)).Example;
            }
            summaries.Add(new ProductProjectSummaryDto(
                product.Id,
                product.Code,
                product.Name,
                isSerialized,
                productIdsWithBom.Contains(product.Id),
                productIdsWithRouting.Contains(product.Id),
                example));
        }
        return summaries;
    }

    public async Task<ProductProjectDto> CreateAsync(ProductProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        Validate(request);
        var steps = new List<string>();
        var productCode = request.ProductCode.Trim();

        if (await db.Products.AnyAsync(product => product.Code == productCode, cancellationToken)
            || await db.Materials.AnyAsync(material => material.Code == productCode, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.ProductCode), $"A product or material with the code {productCode} exists already. Choose another code.");
        }

        var unit = await UnitAsync(request.UnitCode, cancellationToken);
        var plant = await db.Plants.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == (request.PlantCode ?? DefaultPlantCode), cancellationToken)
            ?? throw new ValidationFailedException(nameof(request.PlantCode), $"Plant {request.PlantCode ?? DefaultPlantCode} does not exist.");
        var workCenter = await db.WorkCenters.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Code == (request.WorkCenterCode ?? DefaultWorkCenterCode), cancellationToken)
            ?? throw new ValidationFailedException(nameof(request.WorkCenterCode), $"Work center {request.WorkCenterCode ?? DefaultWorkCenterCode} does not exist.");
        var line = await db.ProductionLines.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == workCenter.ProductionLineId, cancellationToken);

        // ---- materials and product -------------------------------------------------------------------
        var finishedMaterial = await materialService.CreateAsync(
            new MaterialRequest(productCode, request.ProductName.Trim(), "Finished product of the product project", MaterialType.FinishedGood,
                unit.Id, null, IsLotControlled: false, IsSerialControlled: request.IsSerialized, null, null),
            cancellationToken);
        steps.Add($"Material {finishedMaterial.Code} created ({(request.IsSerialized ? "serial-controlled: every unit has its own serial number" : "not serialized: quantity only")}).");

        var componentMaterialIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var component in request.Components)
        {
            var componentUnit = await UnitAsync(component.UnitCode, cancellationToken);
            var existing = await db.Materials.AsNoTracking().FirstOrDefaultAsync(material => material.Code == component.MaterialCode.Trim(), cancellationToken);
            if (existing is not null)
            {
                componentMaterialIds[component.MaterialCode] = existing.Id;
                steps.Add($"Material {existing.Code} exists already and is used as it is.");
                continue;
            }
            var created = await materialService.CreateAsync(
                new MaterialRequest(component.MaterialCode.Trim(), component.MaterialName.Trim(), null, MaterialType.Component,
                    componentUnit.Id, null, IsLotControlled: false, IsSerialControlled: false, null, null),
                cancellationToken);
            componentMaterialIds[component.MaterialCode] = created.Id;
            steps.Add($"Component material {created.Code} created.");
        }

        var product = await productService.CreateAsync(
            new ProductRequest(productCode, request.ProductName.Trim(), "Created by a product project", null, unit.Id, finishedMaterial.Id, IndustryType.General),
            cancellationToken);
        steps.Add($"Product {product.Code} created.");

        // ---- bill of materials -------------------------------------------------------------------------
        var bom = await bomService.CreateAsync(
            new BomRequest(product.Id, BomUsage.Manufacturing, plant.Id, null, 1, $"{productCode} standard BOM", null, 1, unit.Id),
            cancellationToken);
        var bomRevisionId = bom.Revisions[0].Id;
        await bomService.EditRevisionAsync(bom.Id, bomRevisionId, new EngineeringRevisionRequest("A", "Initial BOM of the product project", null), cancellationToken);
        foreach (var component in request.Components)
        {
            var componentUnit = await UnitAsync(component.UnitCode, cancellationToken);
            await bomService.AddItemAsync(
                bom.Id,
                bomRevisionId,
                new BomItemRequest(null, componentMaterialIds[component.MaterialCode], component.QuantityPerUnit, componentUnit.Id,
                    OperationNumber: component.OperationNumber, IsBackflushed: component.IsBackflushed),
                cancellationToken);
        }
        await bomService.SubmitRevisionAsync(bom.Id, bomRevisionId, cancellationToken);
        await revisionReleaser.ReleaseBomRevisionAsync(bom.Id, bomRevisionId, cancellationToken);
        steps.Add($"BOM revision A with {request.Components.Count} components released.");

        // ---- routing ---------------------------------------------------------------------------------
        var routing = await routingService.CreateAsync(
            new RoutingRequest($"{productCode}-RT", product.Id, RoutingType.Standard, 1, $"{productCode} standard routing", null, plant.Id, line?.Id),
            cancellationToken);
        var routingRevisionId = routing.Revisions[0].Id;
        foreach (var operation in request.Operations.OrderBy(candidate => candidate.OperationNumber))
        {
            await routingService.AddOperationAsync(
                routing.Id,
                routingRevisionId,
                new RoutingOperationRequest(operation.OperationNumber, operation.Name, operation.Type, WorkCenterId: workCenter.Id,
                    SetupTimeSeconds: operation.SetupTimeSeconds, CycleTimeSeconds: operation.CycleTimeSeconds,
                    WorkInstructions: operation.WorkInstructions),
                cancellationToken);
        }
        await routingService.EditRevisionAsync(routing.Id, routingRevisionId, new EngineeringRevisionRequest("A", "Initial routing of the product project", null), cancellationToken);
        await routingService.SubmitRevisionAsync(routing.Id, routingRevisionId, cancellationToken);
        await revisionReleaser.ReleaseRoutingRevisionAsync(routing.Id, routingRevisionId, cancellationToken);
        steps.Add($"Routing revision A with {request.Operations.Count} operations at work center {workCenter.Code} released.");

        // ---- serial numbers ---------------------------------------------------------------------------
        string? example = null;
        if (request.IsSerialized)
        {
            var scheme = await serializationService.SaveSchemeAsync(
                finishedMaterial.Id,
                new SaveSerialSchemeRequest(request.SerialPattern ?? "SN{YY}-{SEQ}", 5, 1, SerialResetPolicy.Never),
                cancellationToken);
            example = scheme.Example;
            steps.Add($"Serial number scheme {scheme.Pattern} saved. The first unit gets {scheme.Example}.");
        }

        return new ProductProjectDto(
            product.Id, product.Code, product.Name, finishedMaterial.Id, request.IsSerialized, bom.Id, routing.Id,
            plant.Id, plant.Code, line?.Id, line?.Code, example, steps);
    }

    public async Task<WalkthroughResultDto> RunWalkthroughAsync(WalkthroughRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Execute, cancellationToken);
        await guard.DemandAsync(Permissions.Production.Plan, cancellationToken);
        if (request.Quantity is < 1 or > 50)
        {
            throw new ValidationFailedException(nameof(request.Quantity), "The walkthrough runs between 1 and 50 units.");
        }
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == request.ProductId, cancellationToken)
            ?? throw new ValidationFailedException(nameof(request.ProductId), "The product does not exist.");
        var material = product.MaterialId is { } materialId
            ? await db.Materials.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == materialId, cancellationToken)
            : null;
        var isSerialized = material?.IsSerialControlled == true;

        var bom = await db.Boms.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.ProductId == product.Id && candidate.IsActive, cancellationToken);
        var routing = await db.Routings.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.ProductId == product.Id && candidate.IsActive, cancellationToken)
            ?? throw new ValidationFailedException(nameof(request.ProductId), "The product has no routing. Create the product project first.");
        var plantId = routing.PlantId ?? bom?.PlantId
            ?? (await db.Plants.AsNoTracking().OrderBy(candidate => candidate.Code).FirstAsync(cancellationToken)).Id;
        var lineId = request.ProductionLineId ?? await DefaultLineIdAsync(routing, cancellationToken);

        var steps = new List<string>();
        var order = await orderService.CreateAsync(
            new CreateOrderRequest(product.Id, plantId, request.Quantity, ProductionLineId: lineId, Release: true),
            cancellationToken);
        steps.Add($"Order {order.Number} for {request.Quantity} units created and released on line {order.LineCode}.");

        var serialNumbers = new List<string>();
        if (isSerialized)
        {
            var reserved = await serializationService.ReserveAsync(
                material!.Id,
                new ReserveSerialNumbersRequest(request.Quantity, order.Number, order.LineCode, order.PlantCode),
                cancellationToken);
            serialNumbers.AddRange(reserved.SerialNumbers);
            steps.Add($"{serialNumbers.Count} unit numbers generated: {serialNumbers[0]} to {serialNumbers[^1]}.");
        }

        foreach (var operation in order.Operations.OrderBy(candidate => candidate.OperationNumber))
        {
            await shopFloorService.StartAsync(operation.Id, new StartRequest(), cancellationToken);
            if (isSerialized)
            {
                for (var index = 0; index < serialNumbers.Count; index++)
                {
                    var isLastUnit = index == serialNumbers.Count - 1;
                    await shopFloorService.ConfirmAsync(
                        operation.Id,
                        new ConfirmRequest(1, IsFinal: isLastUnit, SerialNumber: serialNumbers[index]),
                        cancellationToken);
                }
            }
            else
            {
                await shopFloorService.ConfirmAsync(operation.Id, new ConfirmRequest(request.Quantity, IsFinal: true), cancellationToken);
            }
            steps.Add($"Operation {operation.OperationNumber} {operation.Name}: {request.Quantity} units reported good.");
        }

        // The order completes itself when the last operation reports its full quantity.
        var completed = await orderService.GetAsync(order.Id, cancellationToken);
        if (completed.Status != OrderStatus.Completed)
        {
            completed = await orderService.CompleteAsync(order.Id, null, cancellationToken);
        }
        steps.Add($"Order {completed.Number} is {completed.Status}.");

        var storageLocation = await db.StorageLocations.AsNoTracking().OrderBy(candidate => candidate.Code).FirstOrDefaultAsync(cancellationToken);
        if (storageLocation is not null && material is not null)
        {
            await orderMaterialService.ReceiveOutputAsync(
                order.Id,
                new OutputReceiptRequest(request.Quantity, storageLocation.Id, SerialNumbers: isSerialized ? serialNumbers : null, ReleaseOnReceipt: true),
                cancellationToken);
            steps.Add($"{request.Quantity} finished units received into stock at {storageLocation.Code}{(isSerialized ? " with their serial numbers" : "")}.");
        }
        else
        {
            steps.Add("No storage location exists, so the finished units were not received into stock.");
        }

        return new WalkthroughResultDto(order.Id, order.Number, completed.Status.ToString(), serialNumbers, steps);
    }

    private static void Validate(ProductProjectRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProductCode) || request.ProductCode.Trim().Length > 40)
        {
            throw new ValidationFailedException(nameof(request.ProductCode), "Enter a product code of at most 40 characters.");
        }
        if (string.IsNullOrWhiteSpace(request.ProductName))
        {
            throw new ValidationFailedException(nameof(request.ProductName), "Enter a product name.");
        }
        if (request.Components.Count == 0)
        {
            throw new ValidationFailedException(nameof(request.Components), "Add at least one component.");
        }
        if (request.Operations.Count == 0)
        {
            throw new ValidationFailedException(nameof(request.Operations), "Add at least one operation.");
        }
        if (request.Components.Any(component => string.IsNullOrWhiteSpace(component.MaterialCode) || component.QuantityPerUnit <= 0))
        {
            throw new ValidationFailedException(nameof(request.Components), "Every component needs a code and a quantity greater than zero.");
        }
        if (request.Operations.GroupBy(operation => operation.OperationNumber).Any(group => group.Count() > 1)
            || request.Operations.Any(operation => operation.OperationNumber <= 0 || string.IsNullOrWhiteSpace(operation.Name) || operation.CycleTimeSeconds <= 0))
        {
            throw new ValidationFailedException(nameof(request.Operations), "Every operation needs a unique number, a name and a cycle time greater than zero.");
        }
    }

    private async Task<UnitOfMeasure> UnitAsync(string unitCode, CancellationToken cancellationToken)
    {
        return await db.UnitsOfMeasure.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == unitCode, cancellationToken)
            ?? throw new ValidationFailedException("unitCode", $"Unit of measure {unitCode} does not exist.");
    }

    private async Task<Guid?> DefaultLineIdAsync(Routing routing, CancellationToken cancellationToken)
    {
        if (routing.ProductionLineId is { } routingLineId)
        {
            return routingLineId;
        }
        return await db.ProductionLines.AsNoTracking()
            .OrderBy(line => line.Code)
            .Select(line => (Guid?)line.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
