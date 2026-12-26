namespace MES.Application.Abstractions;

/// <summary>
/// Takes finished or other stock out of the inventory for a shipment (goods issue) or a scrap decision, and records it
/// in the movement ledger. Implemented by the warehouse module; without it nothing is posted.
/// </summary>
public interface IFinishedGoodsStock
{
    /// <summary>True when stock is really posted (the inventory module is installed).</summary>
    bool PostsStock { get; }

    /// <summary>
    /// Goods issue of one serial number that is in stock: ledger movement and status Shipped. Refuses a serial number
    /// that is not in stock (blocked, already shipped, scrapped, consumed).
    /// </summary>
    Task ShipSerialAsync(string serialNumber, string shipmentNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Goods issue of a plain quantity from the locations that hold the material (largest balance first). Refuses when
    /// the stock does not cover the quantity.
    /// </summary>
    Task ShipQuantityAsync(string materialCode, decimal quantity, string shipmentNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Scraps a serial number that is in stock (ledger movement and status Scrapped). Returns false and does nothing
    /// when the serial number is not in stock: a unit still in production is not stock, so there is nothing to post.
    /// </summary>
    Task<bool> ScrapSerialIfInStockAsync(string serialNumber, string reason, string reference, CancellationToken cancellationToken = default);
}

/// <summary>Used when the inventory module is not installed.</summary>
internal sealed class NoFinishedGoodsStock : IFinishedGoodsStock
{
    public bool PostsStock => false;

    public Task ShipSerialAsync(string serialNumber, string shipmentNumber, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task ShipQuantityAsync(string materialCode, decimal quantity, string shipmentNumber, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<bool> ScrapSerialIfInStockAsync(string serialNumber, string reason, string reference, CancellationToken cancellationToken = default) => Task.FromResult(false);
}
