using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Inventory;
using MES.Domain.Shipping;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Shipping;

public interface IShippingService
{
    Task<PackUnitDto> CreatePackUnitAsync(CreatePackUnitRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<PackUnitDto>> ListPackUnitsAsync(PageRequest page, PackUnitFilter filter, CancellationToken cancellationToken = default);
    Task<PackUnitDto> GetPackUnitAsync(Guid packUnitId, CancellationToken cancellationToken = default);
    Task<PackUnitDto> PackSerialAsync(Guid packUnitId, PackSerialRequest request, CancellationToken cancellationToken = default);
    Task<PackUnitDto> UnpackSerialAsync(Guid packUnitId, string serialNumber, CancellationToken cancellationToken = default);
    Task<PackUnitDto> PackQuantityAsync(Guid packUnitId, PackQuantityRequest request, CancellationToken cancellationToken = default);
    Task<PackUnitDto> CloseAsync(Guid packUnitId, CancellationToken cancellationToken = default);
    Task<PackUnitDto> ReopenAsync(Guid packUnitId, CancellationToken cancellationToken = default);
    Task<PackUnitDto> CancelPackUnitAsync(Guid packUnitId, CancellationToken cancellationToken = default);
    Task<PackUnitDto> PackIntoAsync(Guid childId, PackIntoRequest request, CancellationToken cancellationToken = default);
    Task<PackUnitDto> UnpackAsync(Guid childId, CancellationToken cancellationToken = default);

    Task<ShipmentDto> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ShipmentDto>> ListShipmentsAsync(PageRequest page, ShipmentFilter filter, CancellationToken cancellationToken = default);
    Task<ShipmentDto> GetShipmentAsync(Guid shipmentId, CancellationToken cancellationToken = default);
    Task<ShipmentDto> AddUnitAsync(Guid shipmentId, AddShipmentUnitRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentDto> RemoveUnitAsync(Guid shipmentId, Guid packUnitId, CancellationToken cancellationToken = default);
    Task<ShipmentDto> ShipAsync(Guid shipmentId, ShipRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentDto> CancelShipmentAsync(Guid shipmentId, CancellationToken cancellationToken = default);
    Task<SerialTraceDto> TraceSerialAsync(string serialNumber, CancellationToken cancellationToken = default);

    /// <summary>The printable delivery note of a shipment as an HTML page.</summary>
    Task<string> GetDeliveryNoteHtmlAsync(Guid shipmentId, CancellationToken cancellationToken = default);

    /// <summary>The advance shipping notice (ASN) of a shipment, ready for an ERP or customer system.</summary>
    Task<AdvanceShippingNoticeDto> GetAdvanceShippingNoticeAsync(Guid shipmentId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Packaging and shipping: cartons, pallets and containers (handling units) that hold serial-numbered units or a
/// quantity, nested into each other, and shipments that carry closed handling units to a customer. A serial number
/// can be in one active handling unit only, must be in stock and must have no open defect.
/// </summary>
internal sealed class ShippingService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IUnitBookingGate bookingGate,
    IFinishedGoodsStock finishedGoodsStock) : IShippingService
{
    // ---- handling units ---------------------------------------------------------------------------

    public async Task<PackUnitDto> CreatePackUnitAsync(CreatePackUnitRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var number = await NextNumberAsync("HU", db.PackUnits.IgnoreQueryFilters().Select(unit => unit.Number), db.PackUnits.Local.Select(unit => unit.Number), cancellationToken);
        var unit = new PackUnit(number, request.Kind, request.Note);
        db.PackUnits.Add(unit);
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), unit.Id.ToString(), $"{request.Kind} {number} created");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PagedResult<PackUnitDto>> ListPackUnitsAsync(PageRequest page, PackUnitFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Read, cancellationToken);
        var units = db.PackUnits.AsNoTracking().Include(unit => unit.Serials).AsQueryable();
        if (filter.Status is { } status)
        {
            units = units.Where(unit => unit.Status == status);
        }
        if (filter.Kind is { } kind)
        {
            units = units.Where(unit => unit.Kind == kind);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            units = units.Where(unit => EF.Functions.Like(unit.Number.ToUpper(), pattern, "\\"));
        }
        var total = await units.CountAsync(cancellationToken);
        var pageOfUnits = await units.OrderByDescending(unit => unit.CreatedAtUtc).ThenByDescending(unit => unit.Number)
            .Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        var dtos = new List<PackUnitDto>();
        foreach (var unit in pageOfUnits)
        {
            dtos.Add(await ToDtoAsync(unit, cancellationToken));
        }
        return new PagedResult<PackUnitDto>(dtos, total, page.SafePage, page.SafePageSize);
    }

    public async Task<PackUnitDto> GetPackUnitAsync(Guid packUnitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Read, cancellationToken);
        return await ToDtoAsync(await LoadUnitAsync(packUnitId, cancellationToken), cancellationToken);
    }

    public async Task<PackUnitDto> PackSerialAsync(Guid packUnitId, PackSerialRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        var serialNumber = (request.SerialNumber ?? string.Empty).Trim().ToUpperInvariant();
        var matches = await db.SerialUnits.AsNoTracking().Where(serial => serial.SerialNumber == serialNumber).Take(2).ToListAsync(cancellationToken);
        if (matches.Count == 0)
        {
            throw new ValidationFailedException("serialNumber", $"Serial number {serialNumber} does not exist.");
        }
        if (matches.Count > 1)
        {
            throw new ValidationFailedException("serialNumber", $"Serial number {serialNumber} exists for several materials.");
        }
        var serialUnit = matches[0];
        if (serialUnit.Status != SerialStatus.InStock)
        {
            throw new ConflictException($"Serial number {serialNumber} is {serialUnit.Status}; only units in stock can be packed.");
        }
        var alreadyPackedIn = await (from packed in db.PackedSerials
                                     join other in db.PackUnits on packed.PackUnitId equals other.Id
                                     where packed.SerialUnitId == serialUnit.Id && other.Status != PackUnitStatus.Cancelled
                                     select other.Number).FirstOrDefaultAsync(cancellationToken);
        if (alreadyPackedIn is not null)
        {
            throw new ConflictException($"Serial number {serialNumber} is already packed in {alreadyPackedIn}.");
        }
        // A unit with an open defect is not packed (same rule as booking it good).
        await bookingGate.EnsureCanBookAsync(new UnitBookingCheck(Guid.Empty, "-", 0, 0, 1, serialNumber), cancellationToken);
        var materialCode = await db.Materials.AsNoTracking().Where(material => material.Id == serialUnit.MaterialId).Select(material => material.Code).FirstAsync(cancellationToken);
        unit.AddSerial(serialUnit.Id, serialUnit.SerialNumber, materialCode);
        db.PackedSerials.Add(unit.Serials.Last());
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), unit.Id.ToString(), $"{unit.Number}: packed {serialNumber}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PackUnitDto> UnpackSerialAsync(Guid packUnitId, string serialNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        var removed = unit.RemoveSerial((serialNumber ?? string.Empty).Trim().ToUpperInvariant());
        db.PackedSerials.Remove(removed);
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), unit.Id.ToString(), $"{unit.Number}: removed {removed.SerialNumber}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PackUnitDto> PackQuantityAsync(Guid packUnitId, PackQuantityRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        var code = (request.MaterialCode ?? string.Empty).Trim().ToUpperInvariant();
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == code, cancellationToken)
            ?? throw new ValidationFailedException("materialCode", $"Material {code} does not exist.");
        if (material.IsSerialControlled)
        {
            throw new ValidationFailedException("materialCode", $"Material {code} is serial-controlled; pack it by serial number.");
        }
        unit.AddQuantity(material.Id, material.Code, request.Quantity);
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), unit.Id.ToString(), $"{unit.Number}: packed {request.Quantity:0.###} {code}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PackUnitDto> CloseAsync(Guid packUnitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        var hasChildren = await db.PackUnits.AnyAsync(child => child.ParentId == unit.Id, cancellationToken);
        unit.Close(hasChildren, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), unit.Id.ToString(), $"{unit.Number} closed");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PackUnitDto> ReopenAsync(Guid packUnitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        unit.Reopen();
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PackUnitDto> CancelPackUnitAsync(Guid packUnitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        if (await db.PackUnits.AnyAsync(child => child.ParentId == unit.Id, cancellationToken))
        {
            throw new ConflictException($"{unit.Number} still holds other handling units; unpack them first.");
        }
        foreach (var packed in unit.Serials.ToList())
        {
            db.PackedSerials.Remove(packed);
        }
        unit.Cancel();
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), unit.Id.ToString(), $"{unit.Number} cancelled");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(unit, cancellationToken);
    }

    public async Task<PackUnitDto> PackIntoAsync(Guid childId, PackIntoRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var child = await LoadUnitAsync(childId, cancellationToken);
        var parent = await LoadUnitAsync(request.ParentId, cancellationToken);
        if (!parent.IsOpen)
        {
            throw new ConflictException($"{parent.Number} is {parent.Status}; reopen it to pack more into it.");
        }
        if (parent.Kind <= child.Kind)
        {
            throw new ConflictException($"A {child.Kind} cannot be packed into a {parent.Kind}; use a larger unit (carton, pallet, container).");
        }
        child.PackInto(parent.Id);
        audit.Record(AuditAction.BusinessEvent, nameof(PackUnit), child.Id.ToString(), $"{child.Number} packed into {parent.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(parent, cancellationToken);
    }

    public async Task<PackUnitDto> UnpackAsync(Guid childId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Pack, cancellationToken);
        var child = await LoadUnitAsync(childId, cancellationToken);
        var parent = child.ParentId is { } parentId ? await LoadUnitAsync(parentId, cancellationToken) : null;
        if (parent is not null && !parent.IsOpen)
        {
            throw new ConflictException($"{parent.Number} is {parent.Status}; reopen it before taking units out.");
        }
        child.Unpack();
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(child, cancellationToken);
    }

    // ---- shipments --------------------------------------------------------------------------------

    public async Task<ShipmentDto> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Ship, cancellationToken);
        Guid? customerId = null;
        string? customerCode = null;
        if (!string.IsNullOrWhiteSpace(request.CustomerCode))
        {
            var code = request.CustomerCode.Trim().ToUpperInvariant();
            var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == code, cancellationToken)
                ?? throw new ValidationFailedException("customerCode", $"Customer {code} does not exist.");
            customerId = customer.Id;
            customerCode = customer.Code;
        }
        var number = await NextNumberAsync("SHP", db.Shipments.IgnoreQueryFilters().Select(shipment => shipment.Number), db.Shipments.Local.Select(shipment => shipment.Number), cancellationToken);
        var shipment = new Shipment(number, customerId, customerCode, request.Carrier, request.Reference);
        db.Shipments.Add(shipment);
        audit.Record(AuditAction.BusinessEvent, nameof(Shipment), shipment.Id.ToString(), $"Shipment {number} created");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(shipment, cancellationToken);
    }

    public async Task<PagedResult<ShipmentDto>> ListShipmentsAsync(PageRequest page, ShipmentFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Read, cancellationToken);
        var shipments = db.Shipments.AsNoTracking().AsQueryable();
        if (filter.Status is { } status)
        {
            shipments = shipments.Where(shipment => shipment.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.CustomerCode))
        {
            var code = filter.CustomerCode.Trim().ToUpperInvariant();
            shipments = shipments.Where(shipment => shipment.CustomerCode == code);
        }
        var total = await shipments.CountAsync(cancellationToken);
        var pageOfShipments = await shipments.OrderByDescending(shipment => shipment.CreatedAtUtc).ThenByDescending(shipment => shipment.Number)
            .Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        var dtos = new List<ShipmentDto>();
        foreach (var shipment in pageOfShipments)
        {
            dtos.Add(await ToDtoAsync(shipment, cancellationToken));
        }
        return new PagedResult<ShipmentDto>(dtos, total, page.SafePage, page.SafePageSize);
    }

    public async Task<ShipmentDto> GetShipmentAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Read, cancellationToken);
        return await ToDtoAsync(await LoadShipmentAsync(shipmentId, cancellationToken), cancellationToken);
    }

    public async Task<string> GetDeliveryNoteHtmlAsync(Guid shipmentId, CancellationToken cancellationToken = default)
        => ShipmentDocuments.BuildDeliveryNoteHtml(await GetShipmentAsync(shipmentId, cancellationToken));

    public async Task<AdvanceShippingNoticeDto> GetAdvanceShippingNoticeAsync(Guid shipmentId, CancellationToken cancellationToken = default)
        => ShipmentDocuments.BuildNotice(await GetShipmentAsync(shipmentId, cancellationToken));

    public async Task<ShipmentDto> AddUnitAsync(Guid shipmentId, AddShipmentUnitRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Ship, cancellationToken);
        var shipment = await LoadShipmentAsync(shipmentId, cancellationToken);
        if (!shipment.IsPlanned)
        {
            throw new ConflictException($"Shipment {shipment.Number} is {shipment.Status}.");
        }
        var unit = await LoadUnitAsync(request.PackUnitId, cancellationToken);
        unit.AssignToShipment(shipment.Id);
        audit.Record(AuditAction.BusinessEvent, nameof(Shipment), shipment.Id.ToString(), $"Shipment {shipment.Number}: added {unit.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(shipment, cancellationToken);
    }

    public async Task<ShipmentDto> RemoveUnitAsync(Guid shipmentId, Guid packUnitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Ship, cancellationToken);
        var shipment = await LoadShipmentAsync(shipmentId, cancellationToken);
        if (!shipment.IsPlanned)
        {
            throw new ConflictException($"Shipment {shipment.Number} is {shipment.Status}.");
        }
        var unit = await LoadUnitAsync(packUnitId, cancellationToken);
        if (unit.ShipmentId != shipment.Id)
        {
            throw new ConflictException($"{unit.Number} is not on shipment {shipment.Number}.");
        }
        unit.RemoveFromShipment();
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(shipment, cancellationToken);
    }

    public async Task<ShipmentDto> ShipAsync(Guid shipmentId, ShipRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Ship, cancellationToken);
        var shipment = await LoadShipmentAsync(shipmentId, cancellationToken);
        var topUnits = await db.PackUnits.Include(unit => unit.Serials).Where(unit => unit.ShipmentId == shipment.Id).ToListAsync(cancellationToken);
        shipment.Ship(request.TrackingNumber, guard.ActorName, clock.UtcNow, topUnits.Count);
        // A serial number with an open defect that appeared after packing stops the shipment.
        var allSerials = new List<string>();
        var level = topUnits;
        var everyUnit = new List<PackUnit>();
        while (level.Count > 0)
        {
            everyUnit.AddRange(level);
            var levelIds = level.Select(unit => unit.Id).ToList();
            level = await db.PackUnits.Include(unit => unit.Serials).Where(unit => unit.ParentId != null && levelIds.Contains(unit.ParentId.Value)).ToListAsync(cancellationToken);
        }
        foreach (var serial in everyUnit.SelectMany(unit => unit.Serials))
        {
            allSerials.Add(serial.SerialNumber);
            await bookingGate.EnsureCanBookAsync(new UnitBookingCheck(Guid.Empty, "-", 0, 0, 1, serial.SerialNumber), cancellationToken);
        }
        // Goods issue: every serial number and quantity on the shipment leaves the stock (when the inventory module is installed).
        foreach (var packedSerial in everyUnit.SelectMany(unit => unit.Serials))
        {
            await finishedGoodsStock.ShipSerialAsync(packedSerial.SerialNumber, shipment.Number, cancellationToken);
        }
        foreach (var quantityUnit in everyUnit.Where(unit => unit.MaterialCode is not null && unit.Quantity > 0))
        {
            await finishedGoodsStock.ShipQuantityAsync(quantityUnit.MaterialCode!, quantityUnit.Quantity, shipment.Number, cancellationToken);
        }
        foreach (var unit in everyUnit)
        {
            if (unit.Status == PackUnitStatus.Closed)
            {
                unit.MarkShipped();
            }
            else
            {
                unit.MarkChildShipped();
            }
        }
        audit.Record(AuditAction.BusinessEvent, nameof(Shipment), shipment.Id.ToString(), $"Shipment {shipment.Number} shipped with {topUnits.Count} handling unit(s), {allSerials.Count} serial numbers");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(shipment, cancellationToken);
    }

    public async Task<ShipmentDto> CancelShipmentAsync(Guid shipmentId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Ship, cancellationToken);
        var shipment = await LoadShipmentAsync(shipmentId, cancellationToken);
        shipment.Cancel();
        foreach (var unit in await db.PackUnits.Where(existing => existing.ShipmentId == shipment.Id).ToListAsync(cancellationToken))
        {
            unit.RemoveFromShipment();
        }
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(shipment, cancellationToken);
    }

    public async Task<SerialTraceDto> TraceSerialAsync(string serialNumber, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Shipping.Read, cancellationToken);
        var number = (serialNumber ?? string.Empty).Trim().ToUpperInvariant();
        var holder = await (from packed in db.PackedSerials
                            join unit in db.PackUnits on packed.PackUnitId equals unit.Id
                            where packed.SerialNumber == number && unit.Status != PackUnitStatus.Cancelled
                            select unit).AsNoTracking().FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Packed serial number", number);
        var chain = new List<string> { holder.Number };
        var current = holder;
        while (current.ParentId is { } parentId)
        {
            current = await db.PackUnits.AsNoTracking().FirstAsync(unit => unit.Id == parentId, cancellationToken);
            chain.Add(current.Number);
        }
        Shipment? shipment = current.ShipmentId is { } shipmentId
            ? await db.Shipments.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == shipmentId, cancellationToken)
            : null;
        return new SerialTraceDto(number, chain, shipment?.Number, shipment?.Status, shipment?.CustomerCode, shipment?.ShippedAtUtc);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private Task<string> NextNumberAsync(string prefix, IQueryable<string> stored, IEnumerable<string> pending, CancellationToken cancellationToken)
        => DocumentNumbering.NextAsync(prefix, clock.UtcNow, stored, pending, cancellationToken);

    private async Task<PackUnit> LoadUnitAsync(Guid packUnitId, CancellationToken cancellationToken)
    {
        return await db.PackUnits.Include(unit => unit.Serials).FirstOrDefaultAsync(unit => unit.Id == packUnitId, cancellationToken)
            ?? throw new NotFoundException("Handling unit", packUnitId);
    }

    private async Task<Shipment> LoadShipmentAsync(Guid shipmentId, CancellationToken cancellationToken)
    {
        return await db.Shipments.FirstOrDefaultAsync(shipment => shipment.Id == shipmentId, cancellationToken)
            ?? throw new NotFoundException("Shipment", shipmentId);
    }

    private async Task<PackUnitDto> ToDtoAsync(PackUnit unit, CancellationToken cancellationToken)
    {
        var children = await db.PackUnits.AsNoTracking().Include(child => child.Serials)
            .Where(child => child.ParentId == unit.Id).OrderBy(child => child.Number).ToListAsync(cancellationToken);
        var childDtos = new List<PackUnitDto>();
        foreach (var child in children)
        {
            childDtos.Add(await ToDtoAsync(child, cancellationToken));
        }
        var total = unit.Serials.Count + (int)Math.Ceiling(unit.Quantity) + childDtos.Sum(child => child.TotalUnits);
        return new PackUnitDto(
            unit.Id, unit.Number, unit.Kind, unit.Status, unit.Note, unit.MaterialCode, unit.Quantity,
            unit.Serials.Select(serial => serial.SerialNumber).OrderBy(serial => serial).ToList(), childDtos, total);
    }

    private async Task<ShipmentDto> ToDtoAsync(Shipment shipment, CancellationToken cancellationToken)
    {
        var units = await db.PackUnits.AsNoTracking().Include(unit => unit.Serials)
            .Where(unit => unit.ShipmentId == shipment.Id).OrderBy(unit => unit.Number).ToListAsync(cancellationToken);
        var unitDtos = new List<PackUnitDto>();
        foreach (var unit in units)
        {
            unitDtos.Add(await ToDtoAsync(unit, cancellationToken));
        }
        return new ShipmentDto(
            shipment.Id, shipment.Number, shipment.Status, shipment.CustomerCode, shipment.Carrier, shipment.Reference,
            shipment.TrackingNumber, shipment.ShippedAtUtc, shipment.ShippedBy, unitDtos.Sum(unit => unit.TotalUnits), unitDtos);
    }
}
