namespace MES.Domain.Inventory;

/// <summary>Quality status of a lot (batch). Only released lots that have not expired can be issued to production.</summary>
public enum LotStatus
{
    /// <summary>Received or produced, waiting for a quality decision. Can be moved, not issued.</summary>
    Quarantine = 1,
    /// <summary>Free for use.</summary>
    Released = 2,
    /// <summary>Held by quality (for example a suspected defect or a recall). Can be moved, not issued.</summary>
    Blocked = 3,
    /// <summary>The expiry date has passed. Can be moved or scrapped, not issued.</summary>
    Expired = 4,
    /// <summary>Rejected by quality. Final: the stock can only be scrapped or moved.</summary>
    Rejected = 5,
}

/// <summary>Where a lot came from.</summary>
public enum LotOrigin
{
    /// <summary>Goods receipt from a supplier (or another external source).</summary>
    Received = 1,
    /// <summary>Output of a production order.</summary>
    Produced = 2,
}

/// <summary>Where a serialized unit is in its life.</summary>
public enum SerialStatus
{
    /// <summary>In a storage location.</summary>
    InStock = 1,
    /// <summary>Issued to a production order (built into the order's output).</summary>
    Consumed = 2,
    /// <summary>Scrapped. Final.</summary>
    Scrapped = 3,
    /// <summary>Held by quality. Can be moved, not issued.</summary>
    Blocked = 4,
    /// <summary>Handed to a customer on a shipment. Final.</summary>
    Shipped = 5,
}

/// <summary>Kind of stock movement in the inventory ledger.</summary>
public enum MovementType
{
    /// <summary>Stock received from a supplier into a location.</summary>
    GoodsReceipt = 1,
    /// <summary>Stock moved from one location to another (for example from the store to line-side).</summary>
    Transfer = 2,
    /// <summary>Stock issued to a production order component by an operator or store keeper.</summary>
    IssueToOrder = 3,
    /// <summary>Stock given back from a production order to a location.</summary>
    ReturnFromOrder = 4,
    /// <summary>Stock consumed automatically when production is reported (backflush).</summary>
    Backflush = 5,
    /// <summary>Backflushed stock put back because the production report was reversed.</summary>
    BackflushReversal = 6,
    /// <summary>Output of a production order received into a location.</summary>
    ProductionReceipt = 7,
    /// <summary>Stock scrapped from a location.</summary>
    Scrap = 8,
    /// <summary>Stock count correction that adds stock.</summary>
    AdjustmentIn = 9,
    /// <summary>Stock count correction that removes stock.</summary>
    AdjustmentOut = 10,
    /// <summary>Spare parts issued from a location to a maintenance work order.</summary>
    IssueToMaintenance = 11,
    /// <summary>Material weighed into a recipe batch (weighing and dispensing).</summary>
    IssueToBatch = 12,
    /// <summary>Finished goods or other stock handed to a customer on a shipment (goods issue).</summary>
    GoodsIssue = 13,
}

/// <summary>
/// How the stock of backflushed components is handled when production is reported. Set per plant (or globally)
/// with the configuration parameter <c>inventory.backflush.mode</c>.
/// </summary>
public enum BackflushMode
{
    /// <summary>Consumption is recorded on the order only; no stock is posted (the Phase 4 behaviour).</summary>
    RecordOnly = 1,
    /// <summary>
    /// Stock is taken from the plant's line-side locations, earliest expiry first. A production report is refused
    /// when there is not enough usable line-side stock, so every unit stays traceable.
    /// </summary>
    PostStock = 2,
}
