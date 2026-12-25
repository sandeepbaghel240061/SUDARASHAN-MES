using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.Spreadsheets;
using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

/// <summary>
/// Bills of material, one sheet row per item. Rows with the same product, usage, alternative, plant and revision
/// code form one BOM revision. The BOM is created when it does not exist; items are added to a draft revision (or
/// updated when the item number is already there). Revisions are left as drafts: submitting and approving stay
/// with the engineering approval workflow, so an import can never change a released BOM.
/// </summary>
internal sealed class BomImportDefinition(IBomService bomService, IApplicationDbContext db) : IExcelImportDefinition
{
    private Dictionary<string, Guid> _productIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _materialIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _unitIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _plantIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BomDto?> _bomsByKey = [];
    private readonly Dictionary<Guid, IReadOnlyList<BomItemDto>> _itemsByRevisionId = [];
    private readonly HashSet<Guid> _bomsCreatedInThisImport = [];

    public string Key => "boms";
    public string Title => "Bills of material";
    public string Section => "Engineering";
    public string ImportPermission => Permissions.Engineering.Manage;
    public string ExportPermission => Permissions.Engineering.Read;

    public IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Product code", "Code of an existing product.", true, "SMP-DS-100"),
        new("BOM usage", "One of: " + string.Join(", ", Enum.GetNames<BomUsage>()) + ".", true, "Engineering"),
        new("Alternative", "Alternative number, 1 to 99.", false, "9"),
        new("Plant code", "Code of an existing plant, or empty for all plants.", false, ""),
        new("BOM name", "Name of the BOM (used when it is created).", true, "Sample BOM"),
        new("Base quantity", "Quantity of the product the item quantities refer to.", false, "1"),
        new("Base unit", "Code of the unit of the base quantity.", true, "PC"),
        new("Revision code", "Draft revision to put the items in. A new BOM starts with revision A.", true, "A"),
        new("Item number", "Number of the item within the revision (10, 20, ...).", true, "10"),
        new("Material code", "Material number of the component.", true, "SMP-STEEL-10"),
        new("Quantity", "Quantity per base quantity.", true, "2"),
        new("Unit", "Unit code. Empty = the material's base unit.", false, ""),
        new("Category", "One of: " + string.Join(", ", Enum.GetNames<BomItemCategory>()) + ".", false, "Stock"),
        new("Scrap percent", "Expected scrap, 0 to 100.", false, "0"),
        new("Operation number", "Routing operation that consumes the item.", false, ""),
        new("Critical", "Yes or No.", false, "No"),
        new("Backflushed", "Yes or No. Yes = issued automatically when the product is reported.", false, "No"),
    ];

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var summaries = new List<BomSummaryDto>();
        var pageNumber = 1;
        while (true)
        {
            var page = await bomService.ListAsync(
                new PageRequest(pageNumber, PageRequest.MaxPageSize, search, includeInactive), null, null, cancellationToken);
            summaries.AddRange(page.Items);
            if (summaries.Count >= page.TotalCount || page.Items.Count == 0)
            {
                break;
            }
            pageNumber++;
        }
        var exportRows = new List<IReadOnlyList<string>>();
        foreach (var summary in summaries)
        {
            var bom = await bomService.GetAsync(summary.Id, cancellationToken);
            // The effective revision, else the newest one.
            var revision = bom.Revisions.FirstOrDefault(candidate => candidate.RevisionCode == summary.EffectiveRevision)
                ?? bom.Revisions.OrderByDescending(candidate => candidate.CreatedAtUtc).FirstOrDefault();
            if (revision is null)
            {
                continue;
            }
            var detail = await bomService.GetRevisionAsync(bom.Id, revision.Id, cancellationToken);
            foreach (var item in detail.Items)
            {
                exportRows.Add(new[]
                {
                    bom.ProductCode, bom.Usage.ToString(), bom.Alternative.ToString(), bom.PlantCode ?? "", bom.Name,
                    Format(bom.BaseQuantity), bom.BaseUomCode, revision.RevisionCode, item.ItemNumber.ToString(),
                    item.MaterialCode, Format(item.Quantity), item.UomCode, item.Category.ToString(),
                    Format(item.ScrapPercent), item.OperationNumber?.ToString() ?? "", item.IsCritical ? "Yes" : "No",
                    item.IsBackflushed ? "Yes" : "No",
                });
            }
        }
        return exportRows;
    }

    public async Task<IReadOnlyList<IReadOnlyList<string>>> BuildSampleRowsAsync(CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().OrderBy(candidate => candidate.Code)
            .FirstOrDefaultAsync(candidate => candidate.IsActive, cancellationToken);
        var unitCode = product is null
            ? ""
            : await db.UnitsOfMeasure.AsNoTracking().Where(unit => unit.Id == product.BaseUomId)
                .Select(unit => unit.Code).FirstOrDefaultAsync(cancellationToken) ?? "";
        var productMaterialId = product?.MaterialId;
        var components = await db.Materials.AsNoTracking()
            .Where(material => material.Status == MaterialStatus.Active && material.Id != productMaterialId)
            .OrderBy(material => material.Code).Take(2).Select(material => material.Code).ToListAsync(cancellationToken);
        var sampleRows = new List<IReadOnlyList<string>>();
        for (var componentIndex = 0; componentIndex < components.Count; componentIndex++)
        {
            sampleRows.Add(new[]
            {
                product?.Code ?? "", "Engineering", "9", "", "Sample BOM", "1", unitCode, "A",
                ((componentIndex + 1) * 10).ToString(), components[componentIndex], (componentIndex + 1).ToString(),
                "", "Stock", "0", "", "No", "No",
            });
        }
        return sampleRows;
    }

    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _productIdsByCode = await db.Products.AsNoTracking().ToDictionaryAsync(
            product => product.Code, product => product.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _materialIdsByCode = await db.Materials.AsNoTracking().ToDictionaryAsync(
            material => material.Code, material => material.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _unitIdsByCode = await db.UnitsOfMeasure.AsNoTracking().ToDictionaryAsync(
            unit => unit.Code, unit => unit.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _plantIdsByCode = await db.Plants.AsNoTracking().ToDictionaryAsync(
            plant => plant.Code, plant => plant.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _bomsByKey.Clear();
        _itemsByRevisionId.Clear();
        _bomsCreatedInThisImport.Clear();
    }

    public string? KeyOf(ImportRowValues row)
    {
        var plantCode = row.OptionalCode("Plant code") ?? "";
        return string.Join(
            '|',
            row.RequiredCode("Product code"),
            row.RequiredEnum<BomUsage>("BOM usage"),
            row.OptionalInteger("Alternative") ?? 1,
            plantCode,
            row.RequiredText("Revision code"),
            row.RequiredInteger("Item number"));
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        var parts = key.Split('|');
        if (!_productIdsByCode.TryGetValue(parts[0], out var productId))
        {
            return false;
        }
        var plantId = parts[3].Length == 0 ? (Guid?)null : _plantIdsByCode.GetValueOrDefault(parts[3]);
        var bom = await FindBomAsync(productId, Enum.Parse<BomUsage>(parts[1]), int.Parse(parts[2]), plantId, cancellationToken);
        var revision = bom?.Revisions.FirstOrDefault(
            candidate => string.Equals(candidate.RevisionCode, parts[4], StringComparison.OrdinalIgnoreCase));
        if (bom is null || revision is null)
        {
            return false;
        }
        var items = await ItemsOfAsync(bom.Id, revision.Id, cancellationToken);
        return items.Any(item => item.ItemNumber == int.Parse(parts[5]));
    }

    public async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var productCode = row.RequiredCode("Product code");
        var productId = _productIdsByCode.TryGetValue(productCode, out var knownProductId)
            ? knownProductId
            : throw new DomainException($"Unknown product '{productCode}'.");
        var usage = row.RequiredEnum<BomUsage>("BOM usage");
        var alternative = row.OptionalInteger("Alternative") ?? 1;
        Guid? plantId = null;
        if (row.OptionalCode("Plant code") is { } plantCode)
        {
            plantId = _plantIdsByCode.TryGetValue(plantCode, out var knownPlantId)
                ? knownPlantId
                : throw new DomainException($"Unknown plant '{plantCode}'.");
        }
        var materialCode = row.RequiredCode("Material code");
        var materialId = _materialIdsByCode.TryGetValue(materialCode, out var knownMaterialId)
            ? knownMaterialId
            : throw new DomainException($"Unknown material '{materialCode}'.");
        Guid? itemUnitId = null;
        if (row.OptionalCode("Unit") is { } itemUnitCode)
        {
            itemUnitId = _unitIdsByCode.TryGetValue(itemUnitCode, out var knownUnitId)
                ? knownUnitId
                : throw new DomainException($"Unknown unit '{itemUnitCode}'.");
        }

        var bom = await FindBomAsync(productId, usage, alternative, plantId, cancellationToken);
        if (bom is null)
        {
            var baseUnitCode = row.RequiredCode("Base unit");
            var baseUnitId = _unitIdsByCode.TryGetValue(baseUnitCode, out var knownBaseUnitId)
                ? knownBaseUnitId
                : throw new DomainException($"Unknown base unit '{baseUnitCode}'.");
            bom = await bomService.CreateAsync(
                new BomRequest(
                    productId,
                    usage,
                    plantId,
                    null,
                    alternative,
                    row.RequiredText("BOM name"),
                    null,
                    row.OptionalDecimal("Base quantity", 1),
                    baseUnitId),
                cancellationToken);
            _bomsCreatedInThisImport.Add(bom.Id);
            RememberBom(bom, usage, alternative, plantId, productId);
        }

        var revisionCode = row.RequiredText("Revision code");
        var revision = FindRevision(bom, revisionCode);
        if (revision is null)
        {
            // A BOM only accepts a new revision when no draft is open, so a sheet that names another revision code
            // for a BOM with an open draft is refused with the service's own message.
            bom = await bomService.AddRevisionAsync(
                bom.Id, new EngineeringRevisionRequest(revisionCode, "Imported from Excel", null), cancellationToken);
            RememberBom(bom, usage, alternative, plantId, productId);
            revision = FindRevision(bom, revisionCode)
                ?? throw new DomainException($"Revision {revisionCode} could not be created.");
        }
        if (revision.Status != RevisionStatus.Draft)
        {
            throw new DomainException(
                $"Revision {revision.RevisionCode} is {revision.Status}; only a draft revision can be changed. Use a new revision code.");
        }

        var itemNumber = row.RequiredInteger("Item number");
        var itemRequest = new BomItemRequest(
            itemNumber,
            materialId,
            row.OptionalDecimal("Quantity", 0),
            itemUnitId,
            row.OptionalEnum<BomItemCategory>("Category") ?? BomItemCategory.Stock,
            row.OptionalDecimal("Scrap percent"),
            false,
            row.OptionalInteger("Operation number"),
            null,
            1,
            100,
            null,
            null,
            null,
            null,
            row.OptionalBoolean("Critical"),
            row.OptionalBoolean("Backflushed"),
            null);
        var existingItems = await ItemsOfAsync(bom.Id, revision.Id, cancellationToken);
        var existingItem = existingItems.FirstOrDefault(item => item.ItemNumber == itemNumber);
        var detail = existingItem is null
            ? await bomService.AddItemAsync(bom.Id, revision.Id, itemRequest, cancellationToken)
            : await bomService.UpdateItemAsync(bom.Id, revision.Id, existingItem.Id, itemRequest, cancellationToken);
        _itemsByRevisionId[revision.Id] = detail.Items;
    }

    /// <summary>
    /// The revision with this code. A BOM created by this import starts with one draft revision that has the
    /// system's code (A); the sheet's code is an alias for it for the rest of the import.
    /// </summary>
    private BomRevisionRef? FindRevision(BomDto bom, string revisionCode)
    {
        var revision = bom.Revisions.FirstOrDefault(
            candidate => string.Equals(candidate.RevisionCode, revisionCode, StringComparison.OrdinalIgnoreCase));
        if (revision is null && _bomsCreatedInThisImport.Contains(bom.Id) && bom.Revisions.Count == 1)
        {
            revision = bom.Revisions[0];
        }
        return revision is null ? null : new BomRevisionRef(revision.Id, revision.RevisionCode, revision.Status);
    }

    private sealed record BomRevisionRef(Guid Id, string RevisionCode, RevisionStatus Status);

    private async Task<BomDto?> FindBomAsync(
        Guid productId, BomUsage usage, int alternative, Guid? plantId, CancellationToken cancellationToken)
    {
        var cacheKey = $"{productId}|{usage}|{alternative}|{plantId}";
        if (_bomsByKey.TryGetValue(cacheKey, out var cachedBom))
        {
            return cachedBom;
        }
        var candidates = await bomService.ListAsync(
            new PageRequest(1, PageRequest.MaxPageSize, null, true), productId, usage, cancellationToken);
        var match = candidates.Items.FirstOrDefault(
            candidate => candidate.Alternative == alternative && candidate.PlantId == plantId);
        var bom = match is null ? null : await bomService.GetAsync(match.Id, cancellationToken);
        _bomsByKey[cacheKey] = bom;
        return bom;
    }

    private void RememberBom(BomDto bom, BomUsage usage, int alternative, Guid? plantId, Guid productId)
    {
        _bomsByKey[$"{productId}|{usage}|{alternative}|{plantId}"] = bom;
    }

    private async Task<IReadOnlyList<BomItemDto>> ItemsOfAsync(Guid bomId, Guid revisionId, CancellationToken cancellationToken)
    {
        if (!_itemsByRevisionId.TryGetValue(revisionId, out var items))
        {
            items = (await bomService.GetRevisionAsync(bomId, revisionId, cancellationToken)).Items;
            _itemsByRevisionId[revisionId] = items;
        }
        return items;
    }

    private static string Format(decimal value) => value.ToString("0.##########", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// Routings, one sheet row per operation. Rows with the same routing code and revision code form one revision.
/// The routing is created when it does not exist; operations go into a draft revision (updated when the operation
/// number is already there). Revisions stay drafts for the engineering approval workflow.
/// </summary>
internal sealed class RoutingImportDefinition(IRoutingService routingService, IApplicationDbContext db) : IExcelImportDefinition
{
    private Dictionary<string, Guid> _productIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _workCenterIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _plantIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _operationIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RoutingDto?> _routingsByCode = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Guid, IReadOnlyList<RoutingOperationDto>> _operationsByRevisionId = [];
    private readonly HashSet<Guid> _routingsCreatedInThisImport = [];

    public string Key => "routings";
    public string Title => "Routings";
    public string Section => "Engineering";
    public string ImportPermission => Permissions.Engineering.Manage;
    public string ExportPermission => Permissions.Engineering.Read;

    public IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Routing code", "Code of the routing (unique).", true, "SMP-RT-1"),
        new("Routing name", "Name (used when it is created).", true, "Sample routing"),
        new("Product code", "Code of an existing product.", true, "SMP-DS-100"),
        new("Routing type", "One of: " + string.Join(", ", Enum.GetNames<RoutingType>()) + ".", false, "Alternate"),
        new("Alternative", "Alternative number, 1 to 99.", false, "9"),
        new("Plant code", "Code of an existing plant, or empty.", false, ""),
        new("Revision code", "Draft revision to put the operations in. A new routing starts with revision A.", true, "A"),
        new("Operation number", "Number of the operation (10, 20, ...).", true, "10"),
        new("Operation name", "Name of the operation.", true, "Sample cutting"),
        new("Operation type", "One of: " + string.Join(", ", Enum.GetNames<OperationType>()) + ".", false, "Machining"),
        new("Work center code", "Code of an existing work center.", false, ""),
        new("Setup seconds", "Setup time per batch in seconds.", false, "300"),
        new("Cycle seconds", "Cycle time per unit in seconds.", false, "45"),
        new("Teardown seconds", "Teardown time in seconds.", false, "0"),
        new("Labor count", "People needed at the same time.", false, "1"),
        new("Work instructions", "Text shown to the operator.", false, "Follow the sample instructions."),
    ];

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var summaries = new List<RoutingSummaryDto>();
        var pageNumber = 1;
        while (true)
        {
            var page = await routingService.ListAsync(
                new PageRequest(pageNumber, PageRequest.MaxPageSize, search, includeInactive), null, cancellationToken);
            summaries.AddRange(page.Items);
            if (summaries.Count >= page.TotalCount || page.Items.Count == 0)
            {
                break;
            }
            pageNumber++;
        }
        var plantCodesById = await db.Plants.AsNoTracking().ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
        var exportRows = new List<IReadOnlyList<string>>();
        foreach (var summary in summaries)
        {
            var routing = await routingService.GetAsync(summary.Id, cancellationToken);
            var revision = routing.Revisions.FirstOrDefault(candidate => candidate.RevisionCode == summary.EffectiveRevision)
                ?? routing.Revisions.OrderByDescending(candidate => candidate.CreatedAtUtc).FirstOrDefault();
            if (revision is null)
            {
                continue;
            }
            var detail = await routingService.GetRevisionAsync(routing.Id, revision.Id, cancellationToken);
            foreach (var operation in detail.Operations)
            {
                exportRows.Add(new[]
                {
                    routing.Code, routing.Name, routing.ProductCode, routing.Type.ToString(), routing.Alternative.ToString(),
                    routing.PlantId is { } plantId ? plantCodesById.GetValueOrDefault(plantId) ?? "" : "",
                    revision.RevisionCode, operation.OperationNumber.ToString(), operation.Name, operation.Type.ToString(),
                    operation.WorkCenterCode ?? "", Format(operation.SetupTimeSeconds), Format(operation.CycleTimeSeconds),
                    Format(operation.TeardownTimeSeconds), Format(operation.LaborCount), operation.WorkInstructions ?? "",
                });
            }
        }
        return exportRows;
    }

    public async Task<IReadOnlyList<IReadOnlyList<string>>> BuildSampleRowsAsync(CancellationToken cancellationToken)
    {
        var productCode = await db.Products.AsNoTracking().Where(product => product.IsActive)
            .OrderBy(product => product.Code).Select(product => product.Code).FirstOrDefaultAsync(cancellationToken) ?? "";
        var workCenterCode = await db.WorkCenters.AsNoTracking().OrderBy(workCenter => workCenter.Code)
            .Select(workCenter => workCenter.Code).FirstOrDefaultAsync(cancellationToken) ?? "";
        string[] SampleRow(string number, string name) =>
        [
            "SMP-RT-1", "Sample routing", productCode, "Alternate", "9", "", "A", number, name, "Machining",
            workCenterCode, "300", "45", "0", "1", "Follow the sample instructions.",
        ];
        return [SampleRow("10", "Sample cutting"), SampleRow("20", "Sample grinding")];
    }

    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _productIdsByCode = await db.Products.AsNoTracking().ToDictionaryAsync(
            product => product.Code, product => product.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _workCenterIdsByCode = await db.WorkCenters.AsNoTracking().ToDictionaryAsync(
            workCenter => workCenter.Code, workCenter => workCenter.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _plantIdsByCode = await db.Plants.AsNoTracking().ToDictionaryAsync(
            plant => plant.Code, plant => plant.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _operationIdsByCode = await db.Operations.AsNoTracking().ToDictionaryAsync(
            operation => operation.Code, operation => operation.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _routingsByCode.Clear();
        _operationsByRevisionId.Clear();
        _routingsCreatedInThisImport.Clear();
    }

    public string? KeyOf(ImportRowValues row)
    {
        return string.Join('|', row.RequiredCode("Routing code"), row.RequiredText("Revision code"), row.RequiredInteger("Operation number"));
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        var parts = key.Split('|');
        var routing = await FindRoutingAsync(parts[0], cancellationToken);
        var revision = routing?.Revisions.FirstOrDefault(
            candidate => string.Equals(candidate.RevisionCode, parts[1], StringComparison.OrdinalIgnoreCase));
        if (routing is null || revision is null)
        {
            return false;
        }
        var operations = await OperationsOfAsync(routing.Id, revision.Id, cancellationToken);
        return operations.Any(operation => operation.OperationNumber == int.Parse(parts[2]));
    }

    public async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var routingCode = row.RequiredCode("Routing code");
        var routing = await FindRoutingAsync(routingCode, cancellationToken);
        if (routing is null)
        {
            var productCode = row.RequiredCode("Product code");
            var productId = _productIdsByCode.TryGetValue(productCode, out var knownProductId)
                ? knownProductId
                : throw new DomainException($"Unknown product '{productCode}'.");
            Guid? plantId = null;
            if (row.OptionalCode("Plant code") is { } plantCode)
            {
                plantId = _plantIdsByCode.TryGetValue(plantCode, out var knownPlantId)
                    ? knownPlantId
                    : throw new DomainException($"Unknown plant '{plantCode}'.");
            }
            routing = await routingService.CreateAsync(
                new RoutingRequest(
                    routingCode,
                    productId,
                    row.OptionalEnum<RoutingType>("Routing type") ?? RoutingType.Standard,
                    row.OptionalInteger("Alternative") ?? 1,
                    row.RequiredText("Routing name"),
                    null,
                    plantId),
                cancellationToken);
            _routingsCreatedInThisImport.Add(routing.Id);
            _routingsByCode[routingCode] = routing;
        }

        var revisionCode = row.RequiredText("Revision code");
        var revision = FindRevision(routing, revisionCode);
        if (revision is null)
        {
            routing = await routingService.AddRevisionAsync(
                routing.Id, new EngineeringRevisionRequest(revisionCode, "Imported from Excel", null), cancellationToken);
            _routingsByCode[routingCode] = routing;
            revision = FindRevision(routing, revisionCode)
                ?? throw new DomainException($"Revision {revisionCode} could not be created.");
        }
        if (revision.Status != RevisionStatus.Draft)
        {
            throw new DomainException(
                $"Revision {revision.RevisionCode} is {revision.Status}; only a draft revision can be changed. Use a new revision code.");
        }

        Guid? workCenterId = null;
        if (row.OptionalCode("Work center code") is { } workCenterCode)
        {
            workCenterId = _workCenterIdsByCode.TryGetValue(workCenterCode, out var knownWorkCenterId)
                ? knownWorkCenterId
                : throw new DomainException($"Unknown work center '{workCenterCode}'.");
        }
        var operationNumber = row.RequiredInteger("Operation number");
        var operationRequest = new RoutingOperationRequest(
            operationNumber,
            row.RequiredText("Operation name"),
            row.OptionalEnum<OperationType>("Operation type") ?? OperationType.Processing,
            null,
            null,
            workCenterId,
            null,
            null,
            row.OptionalDecimal("Setup seconds"),
            row.OptionalDecimal("Cycle seconds"),
            row.OptionalDecimal("Teardown seconds"),
            1,
            null,
            row.OptionalDecimal("Labor count", 1),
            null,
            true,
            row.OptionalText("Work instructions"));
        var existingOperations = await OperationsOfAsync(routing.Id, revision.Id, cancellationToken);
        var existingOperation = existingOperations.FirstOrDefault(operation => operation.OperationNumber == operationNumber);
        var detail = existingOperation is null
            ? await routingService.AddOperationAsync(routing.Id, revision.Id, operationRequest, cancellationToken)
            : await routingService.UpdateOperationAsync(routing.Id, revision.Id, existingOperation.Id, operationRequest, cancellationToken);
        _operationsByRevisionId[revision.Id] = detail.Operations;
    }

    private RoutingRevisionRef? FindRevision(RoutingDto routing, string revisionCode)
    {
        var revision = routing.Revisions.FirstOrDefault(
            candidate => string.Equals(candidate.RevisionCode, revisionCode, StringComparison.OrdinalIgnoreCase));
        if (revision is null && _routingsCreatedInThisImport.Contains(routing.Id) && routing.Revisions.Count == 1)
        {
            revision = routing.Revisions[0];
        }
        return revision is null ? null : new RoutingRevisionRef(revision.Id, revision.RevisionCode, revision.Status);
    }

    private sealed record RoutingRevisionRef(Guid Id, string RevisionCode, RevisionStatus Status);

    private async Task<RoutingDto?> FindRoutingAsync(string routingCode, CancellationToken cancellationToken)
    {
        if (_routingsByCode.TryGetValue(routingCode, out var cachedRouting))
        {
            return cachedRouting;
        }
        var page = await routingService.ListAsync(
            new PageRequest(1, PageRequest.MaxPageSize, routingCode, true), null, cancellationToken);
        var match = page.Items.FirstOrDefault(candidate => string.Equals(candidate.Code, routingCode, StringComparison.OrdinalIgnoreCase));
        var routing = match is null ? null : await routingService.GetAsync(match.Id, cancellationToken);
        _routingsByCode[routingCode] = routing;
        return routing;
    }

    private async Task<IReadOnlyList<RoutingOperationDto>> OperationsOfAsync(
        Guid routingId, Guid revisionId, CancellationToken cancellationToken)
    {
        if (!_operationsByRevisionId.TryGetValue(revisionId, out var operations))
        {
            operations = (await routingService.GetRevisionAsync(routingId, revisionId, cancellationToken)).Operations;
            _operationsByRevisionId[revisionId] = operations;
        }
        return operations;
    }

    private static string Format(decimal value) => value.ToString("0.##########", System.Globalization.CultureInfo.InvariantCulture);
}
