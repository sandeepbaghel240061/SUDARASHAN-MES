using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Production;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Production;

/// <summary>Settings of the production module (configuration section "Production").</summary>
public sealed class ProductionOptions
{
    public const string Section = "Production";

    /// <summary>Run the production housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 3600;

    /// <summary>A closed or cancelled order is copied to the historical database (ODS) this many days after its last change.</summary>
    public int ArchiveAfterDays { get; set; } = 90;

    /// <summary>
    /// Every production order is assigned to exactly one production line: required when the order is created (also
    /// from the ERP), released and rescheduled, and the line cannot be changed after release. Set to false only for
    /// plants that do not work with lines.
    /// </summary>
    public bool RequireProductionLine { get; set; } = true;

    /// <summary>Orders archived per round.</summary>
    public int ArchiveBatchSize { get; set; } = 100;
}

public interface IOrderArchiveService
{
    /// <summary>Archives closed and cancelled orders now (supervisor right). Without a number of days the configured age is used.</summary>
    Task<ArchiveRunResultDto> RunAsync(int? olderThanDays, CancellationToken cancellationToken = default);

    Task<PagedResult<ArchivedOrderSummaryDto>> ListAsync(
        PageRequest page,
        DateTimeOffset? finishedFromUtc,
        DateTimeOffset? finishedToUtc,
        CancellationToken cancellationToken = default);

    Task<ArchivedOrderDto> GetAsync(Guid orderId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Moves the history of finished orders to the historical database (ODS). The complete order (operations,
/// components, confirmations and history) is written there as a snapshot; the live database (PDS) keeps the order
/// row, because stock lots, genealogy and quality records refer to it, and marks it archived so it no longer shows
/// in the live order lists. Without a historical database nothing is archived.
/// </summary>
internal sealed class OrderArchiveService(
    ProductionData data,
    ProductionMapper mapper,
    IProductionOrderArchive archive,
    IAccessGuard guard,
    IAuditTrail audit,
    ICurrentUser currentUser,
    IClock clock,
    IOptions<ProductionOptions> options) : IOrderArchiveService
{
    private static readonly JsonSerializerOptions SnapshotOptions = CreateSnapshotOptions();

    private IApplicationDbContext Db => data.Db;

    public async Task<ArchiveRunResultDto> RunAsync(int? olderThanDays, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Supervise, cancellationToken);
        return await ArchiveFinishedOrdersAsync(olderThanDays, cancellationToken);
    }

    /// <summary>The archiving itself, without a permission check; also used by the background housekeeping.</summary>
    public async Task<ArchiveRunResultDto> ArchiveFinishedOrdersAsync(
        int? olderThanDays,
        CancellationToken cancellationToken = default)
    {
        if (!archive.IsConfigured)
        {
            return new ArchiveRunResultDto(false, 0, 0);
        }
        var settings = options.Value;
        var cutoff = clock.UtcNow.AddDays(-Math.Max(0, olderThanDays ?? settings.ArchiveAfterDays));
        var batchSize = Math.Max(1, settings.ArchiveBatchSize);
        var candidateIds = await Db.ProductionOrders
            .AsNoTracking()
            .Where(productionOrder => productionOrder.ArchivedAtUtc == null
                && (productionOrder.Status == OrderStatus.Closed || productionOrder.Status == OrderStatus.Cancelled)
                && !productionOrder.Events.Any(orderEvent => orderEvent.OccurredAtUtc > cutoff))
            .OrderBy(productionOrder => productionOrder.Number)
            .Select(productionOrder => productionOrder.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        var archivedCount = 0;
        var failedCount = 0;
        foreach (var orderId in candidateIds)
        {
            try
            {
                await ArchiveOneAsync(orderId, cancellationToken);
                archivedCount = archivedCount + 1;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount = failedCount + 1;
            }
        }
        return new ArchiveRunResultDto(true, archivedCount, failedCount);
    }

    private async Task ArchiveOneAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await data.LoadAsync(orderId, cancellationToken);
        var orderDto = await mapper.OrderAsync(order, cancellationToken);
        var finishedAtUtc = order.Events.Count == 0
            ? order.ActualEnd ?? clock.UtcNow
            : order.Events.Max(orderEvent => orderEvent.OccurredAtUtc);
        var archivedOrder = new ArchivedProductionOrder(
            order.Id,
            order.TenantId,
            order.Number,
            order.Type.ToString(),
            order.Status.ToString(),
            orderDto.ProductCode,
            orderDto.ProductName,
            orderDto.PlantCode,
            order.Quantity,
            order.GoodQuantity,
            order.ScrapQuantity,
            order.ExternalReference,
            order.BatchNumber,
            order.Priority,
            order.DueDate,
            order.ActualStart,
            order.ActualEnd,
            finishedAtUtc,
            JsonSerializer.Serialize(orderDto, SnapshotOptions));

        // Write to the historical database first; only then mark the live order. A failure in between leaves the
        // order unmarked, and the next round writes the snapshot again (the archive replaces the same id).
        await archive.ArchiveAsync(archivedOrder, cancellationToken);
        order.MarkArchived(clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ProductionOrder),
            order.Id.ToString(),
            $"Production order {order.Number} archived to the historical database");
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<ArchivedOrderSummaryDto>> ListAsync(
        PageRequest page,
        DateTimeOffset? finishedFromUtc,
        DateTimeOffset? finishedToUtc,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        if (!archive.IsConfigured || currentUser.TenantId is not { } tenantId)
        {
            return new PagedResult<ArchivedOrderSummaryDto>([], 0, page.SafePage, page.SafePageSize);
        }
        var archivePage = await archive.ListAsync(
            new ArchivedProductionOrderQuery(
                tenantId,
                page.Search,
                finishedFromUtc,
                finishedToUtc,
                page.Skip,
                page.SafePageSize),
            cancellationToken);
        return new PagedResult<ArchivedOrderSummaryDto>(
            archivePage.Orders.Select(ToSummary).ToList(),
            archivePage.Total,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<ArchivedOrderDto> GetAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Production.Read, cancellationToken);
        if (!archive.IsConfigured || currentUser.TenantId is not { } tenantId)
        {
            throw new NotFoundException("Archived production order", orderId);
        }
        var archivedOrder = await archive.GetAsync(tenantId, orderId, cancellationToken)
            ?? throw new NotFoundException("Archived production order", orderId);
        using var document = JsonDocument.Parse(archivedOrder.SnapshotJson);
        return new ArchivedOrderDto(ToSummary(archivedOrder), document.RootElement.Clone());
    }

    private static ArchivedOrderSummaryDto ToSummary(ArchivedProductionOrder archivedOrder)
    {
        return new ArchivedOrderSummaryDto(
            archivedOrder.Id,
            archivedOrder.Number,
            archivedOrder.Type,
            archivedOrder.Status,
            archivedOrder.ProductCode,
            archivedOrder.ProductName,
            archivedOrder.PlantCode,
            archivedOrder.Quantity,
            archivedOrder.GoodQuantity,
            archivedOrder.ScrapQuantity,
            archivedOrder.ExternalReference,
            archivedOrder.BatchNumber,
            archivedOrder.Priority,
            archivedOrder.DueDate,
            archivedOrder.ActualStart,
            archivedOrder.ActualEnd,
            archivedOrder.FinishedAtUtc);
    }

    private static JsonSerializerOptions CreateSnapshotOptions()
    {
        var serializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        serializerOptions.Converters.Add(new JsonStringEnumConverter());
        return serializerOptions;
    }
}
