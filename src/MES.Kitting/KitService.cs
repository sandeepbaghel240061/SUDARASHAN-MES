using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Kitting;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using MES.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace MES.Kitting;

public interface IKitService
{
    Task<KitDto> CreateAsync(CreateKitRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<KitDto>> ListAsync(PageRequest page, KitFilter filter, CancellationToken cancellationToken = default);
    Task<KitDto> GetAsync(Guid kitId, CancellationToken cancellationToken = default);
    Task<KitDto> PickAsync(Guid kitId, Guid lineId, PickKitLineRequest request, CancellationToken cancellationToken = default);
    Task<KitDto> ClearPickAsync(Guid kitId, Guid lineId, CancellationToken cancellationToken = default);
    Task<KitDto> IssueAsync(Guid kitId, CancellationToken cancellationToken = default);
    Task<KitDto> CancelAsync(Guid kitId, CancelKitRequest request, CancellationToken cancellationToken = default);
}

internal sealed class KitService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IOrderMaterialService orderMaterials) : IKitService
{
    private const string NumberPrefix = "KIT";

    public async Task<KitDto> CreateAsync(CreateKitRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Manage, cancellationToken);
        var orderNumber = (request.ProductionOrderNumber ?? string.Empty).Trim();
        var order = await db.ProductionOrders.AsNoTracking().FirstOrDefaultAsync(existing => existing.Number == orderNumber, cancellationToken)
            ?? throw new ValidationFailedException("productionOrderNumber", $"Production order {orderNumber} does not exist.");
        var openKitExists = await db.Kits.AnyAsync(
            kit => kit.ProductionOrderId == order.Id && kit.Status != KitStatus.Issued && kit.Status != KitStatus.Cancelled,
            cancellationToken);
        if (openKitExists)
        {
            throw new ConflictException($"Order {orderNumber} already has an open kit.");
        }

        var materials = await orderMaterials.GetAsync(order.Id, cancellationToken);
        var lineData = materials.Components
            .Where(component => component.OpenQuantity > 0 && !component.IsSerialControlled)
            .OrderBy(component => component.ItemNumber)
            .Select(component => new KitLineData(
                component.ComponentId,
                component.ItemNumber,
                component.MaterialId,
                component.MaterialCode,
                component.MaterialName,
                component.OpenQuantity,
                component.ComponentUomCode,
                component.IsLotControlled,
                component.ShortQuantity,
                component.IsBackflushed))
            .ToList();
        var number = await NextNumberAsync(cancellationToken);
        var kit = new Kit(number, order.Id, order.Number, request.StagingArea, request.RequiredByUtc, lineData);
        db.Kits.Add(kit);
        audit.Record(AuditAction.BusinessEvent, nameof(Kit), kit.Id.ToString(), $"Kit {number} created for order {order.Number} with {lineData.Count} lines");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(kit);
    }

    public async Task<PagedResult<KitDto>> ListAsync(PageRequest page, KitFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Read, cancellationToken);
        var kits = db.Kits.AsNoTracking().Include(kit => kit.Lines).AsQueryable();
        if (filter.Status is { } status)
        {
            kits = kits.Where(kit => kit.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.ProductionOrderNumber))
        {
            var orderNumber = filter.ProductionOrderNumber.Trim();
            kits = kits.Where(kit => kit.ProductionOrderNumber == orderNumber);
        }
        var total = await kits.CountAsync(cancellationToken);
        var pageOfKits = await kits
            .OrderByDescending(kit => kit.CreatedAtUtc)
            .ThenByDescending(kit => kit.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<KitDto>(pageOfKits.Select(ToDto).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<KitDto> GetAsync(Guid kitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Read, cancellationToken);
        return ToDto(await LoadAsync(kitId, cancellationToken));
    }

    public async Task<KitDto> PickAsync(Guid kitId, Guid lineId, PickKitLineRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Pick, cancellationToken);
        var kit = await LoadAsync(kitId, cancellationToken);
        var locationExists = await db.StorageLocations.AsNoTracking().AnyAsync(location => location.Id == request.StorageLocationId, cancellationToken);
        if (!locationExists)
        {
            throw new ValidationFailedException("storageLocationId", "The storage location does not exist.");
        }
        string? lotNumber = null;
        if (request.LotId is { } lotId)
        {
            var line = kit.Lines.FirstOrDefault(existing => existing.Id == lineId)
                ?? throw new NotFoundException("Kit line", lineId);
            lotNumber = await db.MaterialLots.AsNoTracking()
                .Where(lot => lot.Id == lotId && lot.MaterialId == line.MaterialId)
                .Select(lot => lot.LotNumber)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("lotId", $"The lot does not belong to {line.MaterialCode}.");
        }
        kit.Pick(lineId, request.Quantity, request.StorageLocationId, request.LotId, lotNumber);
        audit.Record(AuditAction.BusinessEvent, nameof(Kit), kit.Id.ToString(), $"Kit {kit.Number}: picked {request.Quantity:0.###}, status {kit.Status}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(kit);
    }

    public async Task<KitDto> ClearPickAsync(Guid kitId, Guid lineId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Pick, cancellationToken);
        var kit = await LoadAsync(kitId, cancellationToken);
        kit.ClearPick(lineId);
        audit.Record(AuditAction.BusinessEvent, nameof(Kit), kit.Id.ToString(), $"Kit {kit.Number}: pick of a line cleared");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(kit);
    }

    public async Task<KitDto> IssueAsync(Guid kitId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Manage, cancellationToken);
        var kit = await LoadAsync(kitId, cancellationToken);
        if (kit.Status != KitStatus.Staged)
        {
            throw new ConflictException($"Kit {kit.Number} is {kit.Status}; only a fully picked (Staged) kit can be issued.");
        }
        // Each line is issued through the order material service, which moves stock, records the genealogy and the
        // consumption on the order. A failing line stops the issue; lines already issued stay issued, so the
        // kit then remains Staged and the issue can be repeated for the rest by fixing the cause.
        foreach (var line in kit.Lines.Where(existing => existing.PickedQuantity > 0 && !existing.IsBackflushed))
        {
            await orderMaterials.IssueAsync(
                kit.ProductionOrderId,
                new IssueRequest(line.ComponentId, line.PickedQuantity, line.FromStorageLocationId!.Value, line.LotId),
                cancellationToken);
        }
        kit.MarkIssued(clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(Kit), kit.Id.ToString(), $"Kit {kit.Number} issued to order {kit.ProductionOrderNumber}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(kit);
    }

    public async Task<KitDto> CancelAsync(Guid kitId, CancelKitRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Kitting.Manage, cancellationToken);
        var kit = await LoadAsync(kitId, cancellationToken);
        kit.Cancel(request.Reason);
        audit.Record(AuditAction.BusinessEvent, nameof(Kit), kit.Id.ToString(), $"Kit {kit.Number} cancelled: {request.Reason}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(kit);
    }

    private Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var storedNumbers = db.Kits.IgnoreQueryFilters().Select(kit => kit.Number);
        var pendingNumbers = db.Kits.Local.Select(kit => kit.Number);
        return DocumentNumbering.NextAsync(NumberPrefix, clock.UtcNow, storedNumbers, pendingNumbers, cancellationToken);
    }

    private async Task<Kit> LoadAsync(Guid kitId, CancellationToken cancellationToken)
    {
        return await db.Kits.Include(kit => kit.Lines).FirstOrDefaultAsync(kit => kit.Id == kitId, cancellationToken)
            ?? throw new NotFoundException("Kit", kitId);
    }

    private static KitDto ToDto(Kit kit)
    {
        var required = kit.Lines.Sum(line => line.RequiredQuantity);
        var picked = kit.Lines.Sum(line => Math.Min(line.PickedQuantity, line.RequiredQuantity));
        return new KitDto(
            kit.Id,
            kit.Number,
            kit.Status,
            kit.ProductionOrderId,
            kit.ProductionOrderNumber,
            kit.StagingArea,
            kit.RequiredByUtc,
            kit.IssuedAtUtc,
            kit.CancelReason,
            required == 0 ? 0 : Math.Round(picked / required * 100, 1),
            kit.Lines
                .OrderBy(line => line.ItemNumber)
                .Select(line => new KitLineDto(
                    line.Id, line.ComponentId, line.ItemNumber, line.MaterialCode, line.MaterialName, line.RequiredQuantity,
                    line.PickedQuantity, line.RemainingQuantity, line.UomCode, line.IsLotControlled, line.LotNumber,
                    line.FromStorageLocationId, line.ShortQuantityAtCreation, line.IsBackflushed))
                .ToList());
    }
}
