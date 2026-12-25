using System.Globalization;
using MES.Application.Abstractions;
using MES.Application.Spreadsheets;
using MES.Domain.Common;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

/// <summary>
/// Production orders, one sheet row per order. The order number is assigned by the system, so the sheet's own
/// "External reference" (for example the ERP order number) identifies the order: a new reference creates an order
/// (routing and BOM are selected automatically, exactly as in the order screen), an existing one updates its
/// planning data (priority, dates, line, batch, notes) as long as the order's status allows it.
/// </summary>
internal sealed class ProductionOrderImportDefinition(
    IProductionOrderService orderService,
    IApplicationDbContext db) : IExcelImportDefinition
{
    private const string DateFormat = "yyyy-MM-dd HH:mm";

    private Dictionary<string, Guid> _productIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _plantIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _lineIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _customerIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, Guid> _orderIdsByReference = new(StringComparer.OrdinalIgnoreCase);

    public string Key => "production-orders";
    public string Title => "Production orders";
    public string Section => "Production";
    public string ImportPermission => Permissions.Production.Plan;
    public string ExportPermission => Permissions.Production.Read;

    public IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("External reference", "Your own number for the order (for example the ERP order). Identifies the order on re-import.", true, "SMP-ORDER-1"),
        new("Product code", "Code of an existing product with a released routing.", true, ""),
        new("Plant code", "Code of an existing plant.", true, ""),
        new("Quantity", "Quantity to produce (new orders only).", true, "1"),
        new("Priority", "1 (most urgent) to 9.", false, "5"),
        new("Planned start", "Date and time as yyyy-mm-dd or yyyy-mm-dd hh:mm.", false, ""),
        new("Due date", "Date and time as yyyy-mm-dd or yyyy-mm-dd hh:mm.", false, ""),
        new("Line code", "Code of an existing production line.", false, ""),
        new("Batch number", "Batch or lot number.", false, ""),
        new("Customer code", "Code of an existing customer.", false, ""),
        new("Notes", "Free text.", false, "Created from the sample file"),
    ];

    public async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var summaries = new List<OrderSummaryDto>();
        var pageNumber = 1;
        while (true)
        {
            var page = await orderService.ListAsync(
                new PageRequest(pageNumber, PageRequest.MaxPageSize, search, includeInactive),
                new OrderListFilter(),
                cancellationToken);
            summaries.AddRange(page.Items);
            if (summaries.Count >= page.TotalCount || page.Items.Count == 0)
            {
                break;
            }
            pageNumber++;
        }
        var referencesByNumber = await db.ProductionOrders.AsNoTracking()
            .Where(order => order.ExternalReference != null)
            .ToDictionaryAsync(order => order.Number, order => order.ExternalReference!, cancellationToken);
        return summaries.Select(summary => (IReadOnlyList<string>)new[]
        {
            referencesByNumber.GetValueOrDefault(summary.Number) ?? summary.Number,
            summary.ProductCode,
            summary.PlantCode ?? "",
            summary.Quantity.ToString("0.##########", CultureInfo.InvariantCulture),
            summary.Priority.ToString(CultureInfo.InvariantCulture),
            summary.PlannedStart?.UtcDateTime.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "",
            summary.DueDate?.UtcDateTime.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "",
            summary.LineCode ?? "",
            summary.BatchNumber ?? "",
            "",
            "",
        }).ToList();
    }

    public async Task<IReadOnlyList<IReadOnlyList<string>>> BuildSampleRowsAsync(CancellationToken cancellationToken)
    {
        // The sample uses the first product and plant that the order screen can really create an order for.
        var plants = await db.Plants.AsNoTracking().OrderBy(candidate => candidate.Code).ToListAsync(cancellationToken);
        var products = await db.Products.AsNoTracking().Where(product => product.IsActive)
            .OrderBy(product => product.Code).Take(400).ToListAsync(cancellationToken);
        var lines = await db.ProductionLines.AsNoTracking().OrderBy(line => line.Code).Take(100).ToListAsync(cancellationToken);

        // A routing can be limited to one production line, so every product is tried without a line first and
        // then with each line.
        var lineCandidates = new List<(Guid? LineId, string LineCode)> { (null, "") };
        lineCandidates.AddRange(lines.Select(line => ((Guid?)line.Id, line.Code)));

        foreach (var plant in plants)
        {
            foreach (var product in products)
            {
                foreach (var (lineId, lineCode) in lineCandidates)
                {
                    try
                    {
                        var source = await orderService.PreviewSourceAsync(product.Id, plant.Id, null, lineId, 1, null, cancellationToken);
                        if (source.RoutingId is null)
                        {
                            continue;
                        }
                    }
                    catch (Exception exception) when (exception is DomainException or MES.Application.Common.ApplicationErrorException)
                    {
                        continue;
                    }
                    return [new[] { "SMP-ORDER-1", product.Code, plant.Code, "1", "5", "", "", lineCode, "", "", "Created from the sample file" }];
                }
            }
        }
        return [];
    }

    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _productIdsByCode = await db.Products.AsNoTracking().ToDictionaryAsync(
            product => product.Code, product => product.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _plantIdsByCode = await db.Plants.AsNoTracking().ToDictionaryAsync(
            plant => plant.Code, plant => plant.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _lineIdsByCode = (await db.ProductionLines.AsNoTracking().ToListAsync(cancellationToken))
            .GroupBy(line => line.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Id, StringComparer.OrdinalIgnoreCase);
        _customerIdsByCode = await db.Customers.AsNoTracking().ToDictionaryAsync(
            customer => customer.Code, customer => customer.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        _orderIdsByReference = (await db.ProductionOrders.AsNoTracking()
                .Where(order => order.ExternalReference != null).ToListAsync(cancellationToken))
            .GroupBy(order => order.ExternalReference!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Id, StringComparer.OrdinalIgnoreCase);
    }

    public string? KeyOf(ImportRowValues row) => row.RequiredText("External reference");

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return Task.FromResult(_orderIdsByReference.ContainsKey(key));
    }

    public async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var reference = row.RequiredText("External reference");
        var priority = row.OptionalInteger("Priority") ?? 5;
        if (priority is < 1 or > 9)
        {
            throw new DomainException("Priority must be between 1 and 9.");
        }
        var plannedStart = ReadMoment(row, "Planned start");
        var dueDate = ReadMoment(row, "Due date");
        if (plannedStart is not null && dueDate is not null && dueDate < plannedStart)
        {
            throw new DomainException("The due date is before the planned start.");
        }
        Guid? lineId = LookUp(_lineIdsByCode, row.OptionalCode("Line code"), "production line");
        var batchNumber = row.OptionalText("Batch number");
        var notes = row.OptionalText("Notes");

        if (recordExists)
        {
            var order = await orderService.GetAsync(_orderIdsByReference[reference], cancellationToken);
            await orderService.UpdatePlanningAsync(
                order.Id,
                new PlanningRequest(
                    priority,
                    plannedStart ?? order.PlannedStart,
                    dueDate ?? order.DueDate,
                    lineId ?? order.ProductionLineId,
                    batchNumber ?? order.BatchNumber,
                    order.OverDeliveryTolerancePercent,
                    notes ?? order.Notes,
                    order.Version),
                cancellationToken);
            return;
        }

        var productId = LookUp(_productIdsByCode, row.RequiredCode("Product code"), "product")!.Value;
        var plantId = LookUp(_plantIdsByCode, row.RequiredCode("Plant code"), "plant")!.Value;
        var quantity = row.OptionalDecimal("Quantity");
        if (quantity <= 0)
        {
            throw new DomainException("Quantity must be greater than zero.");
        }
        var created = await orderService.CreateAsync(
            new CreateOrderRequest(
                productId,
                plantId,
                quantity,
                Mode: MES.Domain.Production.ManufacturingMode.Discrete,
                ProductionLineId: lineId,
                Priority: priority,
                PlannedStart: plannedStart,
                DueDate: dueDate,
                BatchNumber: batchNumber,
                CustomerId: LookUp(_customerIdsByCode, row.OptionalCode("Customer code"), "customer"),
                ExternalReference: reference,
                Notes: notes),
            cancellationToken);
        _orderIdsByReference[reference] = created.Id;
    }

    private static Guid? LookUp(Dictionary<string, Guid> idsByCode, string? code, string what)
    {
        if (code is null)
        {
            return null;
        }
        return idsByCode.TryGetValue(code, out var id) ? id : throw new DomainException($"Unknown {what} '{code}'.");
    }

    private static DateTimeOffset? ReadMoment(ImportRowValues row, string header)
    {
        var cellText = row.Text(header);
        if (cellText.Length == 0)
        {
            return null;
        }
        if (DateTimeOffset.TryParse(
            cellText,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var moment))
        {
            return moment;
        }
        throw new DomainException($"{header} '{cellText}' is not a date and time (use yyyy-mm-dd hh:mm).");
    }
}
