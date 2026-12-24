using System.Globalization;
using System.Text.Json.Nodes;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.MasterData;
using MES.Domain.Common;
using MES.Domain.Integration;
using MES.Domain.MasterData;
using MES.Domain.Production;
using MES.Production;
using Microsoft.EntityFrameworkCore;

namespace MES.Integration;

/// <summary>What a handler did with a document.</summary>
public sealed record InboundHandlerResult(string Reference, string Message);

/// <summary>
/// Turns one kind of incoming document (already translated to the MES field names) into a change in the MES. It
/// works through the normal services, so every rule and permission of those services applies to the caller.
/// </summary>
public interface IInboundHandler
{
    IntegrationEntityType EntityType { get; }

    /// <summary>Reads the business key (material number, external reference) from a translated document.</summary>
    string? BusinessKeyOf(JsonObject document);

    Task<InboundHandlerResult> HandleAsync(JsonObject document, CancellationToken cancellationToken = default);
}

/// <summary>
/// Material master from ERP or PLM. Fields: code, name, description, type (RawMaterial, Component, SemiFinished,
/// FinishedGood, Packaging, Consumable, SparePart), baseUom (unit code), lotControlled, serialControlled,
/// shelfLifeDays, erpReference, status (Draft, Active, Blocked, Obsolete). A material that exists is updated.
/// </summary>
internal sealed class MaterialInboundHandler(
    IApplicationDbContext dbContext,
    IMaterialService materialService) : IInboundHandler
{
    public IntegrationEntityType EntityType => IntegrationEntityType.Material;

    public string? BusinessKeyOf(JsonObject document)
    {
        return FieldMapper.FindText(document, "code")?.Trim().ToUpperInvariant();
    }

    public async Task<InboundHandlerResult> HandleAsync(JsonObject document, CancellationToken cancellationToken = default)
    {
        var code = Required(document, "code").ToUpperInvariant();
        var name = Required(document, "name");
        var description = FieldMapper.FindText(document, "description");
        var materialType = ParseEnum<MaterialType>(Required(document, "type"), "type");
        var unitCode = Required(document, "baseUom").ToUpperInvariant();
        var targetStatus = FieldMapper.FindText(document, "status") is { } statusText
            ? ParseEnum<MaterialStatus>(statusText, "status")
            : (MaterialStatus?)null;

        var unitOfMeasure = await dbContext.UnitsOfMeasure
            .AsNoTracking()
            .FirstOrDefaultAsync(unit => unit.Code == unitCode, cancellationToken)
            ?? throw new ValidationFailedException("baseUom", $"Unit of measure '{unitCode}' does not exist in the MES.");

        var existing = await dbContext.Materials
            .AsNoTracking()
            .FirstOrDefaultAsync(material => material.Code == code, cancellationToken);

        var request = new MaterialRequest(
            code,
            name,
            description,
            materialType,
            unitOfMeasure.Id,
            existing?.ProductFamilyId,
            ParseBoolean(document, "lotControlled", existing?.IsLotControlled ?? false),
            ParseBoolean(document, "serialControlled", existing?.IsSerialControlled ?? false),
            ParseNullableInteger(document, "shelfLifeDays") ?? existing?.ShelfLifeDays,
            FieldMapper.FindText(document, "erpReference") ?? existing?.ErpReference);

        MaterialDto result;
        var verb = "created";
        if (existing is null)
        {
            result = await materialService.CreateAsync(request, cancellationToken);
        }
        else
        {
            verb = "updated";
            result = await materialService.UpdateAsync(existing.Id, request with { Version = existing.Version }, cancellationToken);
        }

        if (targetStatus is { } wantedStatus && wantedStatus != result.Status)
        {
            result = await ChangeStatusStepwiseAsync(result, wantedStatus, cancellationToken);
        }
        return new InboundHandlerResult(result.Code, $"Material {result.Code} {verb} (status {result.Status}).");
    }

    /// <summary>A new material starts in Draft; an ERP that says "Blocked" for it means Active, then Blocked.</summary>
    private async Task<MaterialDto> ChangeStatusStepwiseAsync(
        MaterialDto material,
        MaterialStatus wantedStatus,
        CancellationToken cancellationToken)
    {
        var current = material;
        if (current.Status == MaterialStatus.Draft && wantedStatus == MaterialStatus.Blocked)
        {
            current = await materialService.ChangeStatusAsync(current.Id, MaterialStatus.Active, cancellationToken);
        }
        if (wantedStatus == MaterialStatus.Draft)
        {
            // Nothing can return to Draft; an unchanged material simply stays as it is.
            return current;
        }
        return await materialService.ChangeStatusAsync(current.Id, wantedStatus, cancellationToken);
    }

    internal static string Required(JsonObject document, string field)
    {
        return FieldMapper.FindText(document, field)?.Trim()
            ?? throw new ValidationFailedException(field, $"'{field}' is required.");
    }

    internal static TEnum ParseEnum<TEnum>(string text, string field) where TEnum : struct, Enum
    {
        if (!Enum.TryParse<TEnum>(text.Replace(" ", string.Empty).Replace("_", string.Empty), true, out var value)
            || !Enum.IsDefined(value))
        {
            var allowed = string.Join(", ", Enum.GetNames<TEnum>());
            throw new ValidationFailedException(field, $"'{text}' is not valid. Use one of: {allowed}.");
        }
        return value;
    }

    internal static bool ParseBoolean(JsonObject document, string field, bool defaultValue)
    {
        var text = FieldMapper.FindText(document, field);
        if (text is null)
        {
            return defaultValue;
        }
        return text.Trim().ToLowerInvariant() switch
        {
            "true" or "1" or "yes" or "y" or "x" => true,
            "false" or "0" or "no" or "n" => false,
            _ => throw new ValidationFailedException(field, $"'{text}' is not a yes/no value."),
        };
    }

    internal static int? ParseNullableInteger(JsonObject document, string field)
    {
        var text = FieldMapper.FindText(document, field);
        if (text is null)
        {
            return null;
        }
        if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            || number != decimal.Truncate(number))
        {
            throw new ValidationFailedException(field, $"'{text}' is not a whole number.");
        }
        return (int)number;
    }

    internal static decimal ParseDecimal(JsonObject document, string field)
    {
        var text = Required(document, field);
        if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw new ValidationFailedException(field, $"'{text}' is not a number.");
        }
        return number;
    }

    internal static DateTimeOffset? ParseDate(JsonObject document, string field)
    {
        var text = FieldMapper.FindText(document, field);
        if (text is null)
        {
            return null;
        }
        if (!DateTimeOffset.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var date))
        {
            throw new ValidationFailedException(field, $"'{text}' is not a date.");
        }
        return date;
    }
}

/// <summary>
/// Production orders from the ERP. Fields: externalReference (the ERP order number, required), productCode,
/// plantCode, quantity, uomCode (default: the base unit of the product), plannedStart, dueDate, priority (1-9),
/// batchNumber, customerCode, mode (Discrete, Repetitive, Batch, Process, Hybrid), release (yes/no), notes,
/// action (Release, Hold, Resume, Cancel; for an order that exists), reason (for Hold and Cancel).
/// The ERP order number identifies the order: when an order with it exists, a changed priority, dates, batch and
/// notes are applied while the order is not finished (Created, Released, On hold or In progress), the action is
/// carried out with the rights of the sending account (Release and Cancel need the planning right, Hold and
/// Resume the supervisor right), and nothing is created twice.
/// </summary>
internal sealed class ProductionOrderInboundHandler(
    IApplicationDbContext dbContext,
    IProductionOrderService orderService,
    ErpChangeContext erpChange) : IInboundHandler
{
    public IntegrationEntityType EntityType => IntegrationEntityType.ProductionOrder;

    public string? BusinessKeyOf(JsonObject document)
    {
        return FieldMapper.FindText(document, "externalReference")?.Trim();
    }

    public async Task<InboundHandlerResult> HandleAsync(JsonObject document, CancellationToken cancellationToken = default)
    {
        // From here on the orders that are created or changed are ERP orders, and the ERP-owned fields may change.
        erpChange.IsActive = true;
        var externalReference = MaterialInboundHandler.Required(document, "externalReference");
        var productCode = MaterialInboundHandler.Required(document, "productCode").ToUpperInvariant();
        var plantCode = MaterialInboundHandler.Required(document, "plantCode").ToUpperInvariant();
        var quantity = MaterialInboundHandler.ParseDecimal(document, "quantity");

        var product = await dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(existingProduct => existingProduct.Code == productCode, cancellationToken)
            ?? throw new ValidationFailedException("productCode", $"Product '{productCode}' does not exist in the MES.");
        var plant = await dbContext.Plants
            .AsNoTracking()
            .FirstOrDefaultAsync(existingPlant => existingPlant.Code == plantCode, cancellationToken)
            ?? throw new ValidationFailedException("plantCode", $"Plant '{plantCode}' does not exist in the MES.");

        var existingOrder = await dbContext.ProductionOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                order => order.ExternalReference == externalReference
                    && order.ProductId == product.Id
                    && order.Type == OrderType.Standard,
                cancellationToken);
        var priority = MaterialInboundHandler.ParseNullableInteger(document, "priority");
        var plannedStart = MaterialInboundHandler.ParseDate(document, "plannedStart");
        var dueDate = MaterialInboundHandler.ParseDate(document, "dueDate");
        var batchNumber = FieldMapper.FindText(document, "batchNumber");
        var notes = FieldMapper.FindText(document, "notes");
        var lineCode = FieldMapper.FindText(document, "productionLineCode") ?? FieldMapper.FindText(document, "lineCode");
        Guid? productionLineId = null;
        if (lineCode is not null)
        {
            var normalizedLineCode = lineCode.Trim().ToUpperInvariant();
            var line = await dbContext.ProductionLines
                .AsNoTracking()
                .FirstOrDefaultAsync(existingLine => existingLine.Code == normalizedLineCode, cancellationToken)
                ?? throw new ValidationFailedException("productionLineCode", $"Production line '{lineCode}' does not exist in the MES.");
            productionLineId = line.Id;
        }

        if (existingOrder is not null)
        {
            var actionText = FieldMapper.FindText(document, "action");
            var reasonText = FieldMapper.FindText(document, "reason");
            var releaseExistingOrder = MaterialInboundHandler.ParseBoolean(document, "release", false);
            return await UpdateExistingAsync(
                existingOrder,
                priority,
                plannedStart,
                dueDate,
                batchNumber,
                notes,
                productionLineId,
                actionText,
                reasonText,
                releaseExistingOrder,
                cancellationToken);
        }

        Guid? unitId = null;
        if (FieldMapper.FindText(document, "uomCode") is { } unitCode)
        {
            var unit = await dbContext.UnitsOfMeasure
                .AsNoTracking()
                .FirstOrDefaultAsync(existingUnit => existingUnit.Code == unitCode.ToUpperInvariant(), cancellationToken)
                ?? throw new ValidationFailedException("uomCode", $"Unit of measure '{unitCode}' does not exist in the MES.");
            unitId = unit.Id;
        }
        Guid? customerId = null;
        if (FieldMapper.FindText(document, "customerCode") is { } customerCode)
        {
            var customer = await dbContext.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(existingCustomer => existingCustomer.Code == customerCode.ToUpperInvariant(), cancellationToken)
                ?? throw new ValidationFailedException("customerCode", $"Customer '{customerCode}' does not exist in the MES.");
            customerId = customer.Id;
        }
        var mode = FieldMapper.FindText(document, "mode") is { } modeText
            ? MaterialInboundHandler.ParseEnum<ManufacturingMode>(modeText, "mode")
            : ManufacturingMode.Discrete;

        var request = new CreateOrderRequest(
            product.Id,
            plant.Id,
            quantity,
            mode,
            UomId: unitId,
            Priority: priority ?? 5,
            PlannedStart: plannedStart,
            DueDate: dueDate,
            ProductionLineId: productionLineId,
            BatchNumber: batchNumber,
            CustomerId: customerId,
            ExternalReference: externalReference,
            Notes: notes,
            Release: MaterialInboundHandler.ParseBoolean(document, "release", false),
            Source: OrderSource.Erp);
        var createdOrder = await orderService.CreateAsync(request, cancellationToken);
        return new InboundHandlerResult(
            createdOrder.Number,
            $"Production order {createdOrder.Number} created for ERP order {externalReference}.");
    }

    private async Task<InboundHandlerResult> UpdateExistingAsync(
        ProductionOrder existingOrder,
        int? priority,
        DateTimeOffset? plannedStart,
        DateTimeOffset? dueDate,
        string? batchNumber,
        string? notes,
        Guid? productionLineId,
        string? actionText,
        string? reasonText,
        bool releaseExistingOrder,
        CancellationToken cancellationToken)
    {
        if (existingOrder.Source != OrderSource.Erp)
        {
            return new InboundHandlerResult(
                existingOrder.Number,
                $"Production order {existingOrder.Number} was created in the MES with the same reference; the change from the ERP was not applied.");
        }
        var changeableStatuses = new[]
        {
            OrderStatus.Created,
            OrderStatus.Released,
            OrderStatus.OnHold,
            OrderStatus.InProgress,
        };
        if (!changeableStatuses.Contains(existingOrder.Status))
        {
            return new InboundHandlerResult(
                existingOrder.Number,
                $"Production order {existingOrder.Number} is already {existingOrder.Status}; the change from the ERP was not applied.");
        }
        if (productionLineId is { } requestedLineId && requestedLineId != existingOrder.ProductionLineId && existingOrder.Status != OrderStatus.Created)
        {
            throw new ValidationFailedException(
                "productionLineCode",
                $"Production order {existingOrder.Number} is {existingOrder.Status}; its production line cannot be changed after release.");
        }
        var messages = new List<string>();
        var planning = new PlanningRequest(
            priority ?? existingOrder.Priority,
            plannedStart ?? existingOrder.PlannedStart,
            dueDate ?? existingOrder.DueDate,
            productionLineId ?? existingOrder.ProductionLineId,
            batchNumber ?? existingOrder.BatchNumber,
            existingOrder.OverDeliveryTolerancePercent,
            notes ?? existingOrder.Notes,
            existingOrder.Version);
        await orderService.UpdatePlanningAsync(existingOrder.Id, planning, cancellationToken);
        messages.Add($"Production order {existingOrder.Number} updated from ERP order {existingOrder.ExternalReference}.");

        var action = actionText?.Trim().ToUpperInvariant();
        if (action is null && releaseExistingOrder && existingOrder.Status == OrderStatus.Created)
        {
            action = "RELEASE";
        }
        switch (action)
        {
            case null or "":
                break;
            case "RELEASE":
                await orderService.ReleaseAsync(existingOrder.Id, cancellationToken);
                messages.Add("Released.");
                break;
            case "HOLD":
                await orderService.HoldAsync(existingOrder.Id, reasonText ?? "Put on hold by the ERP", cancellationToken);
                messages.Add("Put on hold.");
                break;
            case "RESUME":
                await orderService.ResumeAsync(existingOrder.Id, cancellationToken);
                messages.Add("Resumed.");
                break;
            case "CANCEL":
                await orderService.CancelAsync(existingOrder.Id, reasonText ?? "Cancelled by the ERP", cancellationToken);
                messages.Add("Cancelled.");
                break;
            default:
                throw new ValidationFailedException(
                    "action",
                    $"Action '{actionText}' is not known. Use Release, Hold, Resume or Cancel.");
        }
        return new InboundHandlerResult(existingOrder.Number, string.Join(" ", messages));
    }
}
