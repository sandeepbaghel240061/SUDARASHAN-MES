namespace MES.Shared.Help;

/// <summary>Help for stock, lots, serial numbers and traceability.</summary>
internal static class InventoryTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/inventory/stock", "Stock", "Stock on hand per material, lot and storage location, in the material's base unit.")
            .Operation("Receive goods", "Press Goods receipt.", "Pick the material, lot, quantity and location.", "Save; lots needing inspection go to quarantine.")
            .Operation("Transfer", "Press Transfer, choose from and to location and quantity.")
            .Operation("Count", "Press Count and type the counted quantity; the difference is booked.")
            .Operation("Scrap", "Press Scrap with quantity and reason.")
            .Field("Usable", "Only released, unexpired lots in unblocked locations can be issued.")
            .Example($"Goods receipt: {DemoDataSet.SteelBarMaterialCode}, lot L-2026-001, 1000 KG, from {DemoDataSet.SupplierCode}, location RM01.")
            .Build();

        yield return HelpTopicBuilder.For("/inventory/lots", "Lots", "Lots (batches) received or produced, with quality status and stock on hand.")
            .Operation("Find a lot", "Filter by material, status or lot number and open a row.")
            .Example("Lot L-2026-001 of the steel bar is Quarantine until its inspection is decided.")
            .Build();

        yield return HelpTopicBuilder.For("/inventory/lots/{LotId}", "Lot detail", "Status, stock and history of one lot.")
            .Operation("Release or block", "Press Release when it is good, Block to stop use, Reject to scrap it.")
            .Operation("Change expiry", "Press Change expiry, enter the new date and a reason.")
            .Operation("Trace", "Press Trace to see where the lot came from and went.")
            .Operation("Raise a problem", "Press Raise nonconformance.")
            .Example("Block lot L-2026-001 after the supplier reports a hardness problem, then Trace to find the orders that used it.")
            .Build();

        yield return HelpTopicBuilder.For("/inventory/serial-numbers", "Serial numbers", "Individually tracked units: location, lot and orders.")
            .Operation("Trace, block, unblock", "Search a serial number, then press Trace, Block or Unblock.")
            .Example("Serial PUMP-000123 was made by order PO-1001 from lot L-2026-001.")
            .Build();

        yield return HelpTopicBuilder.For("/inventory/movements", "Stock movements", "The inventory ledger, newest first. Old movements come from the historical database (marked ODS).")
            .Operation("Review", "Filter by material, type or date.")
            .Example("Receipt +1000 KG, then Issue -125 KG to PO-1001.")
            .Build();

        yield return HelpTopicBuilder.For("/inventory/orders/{OrderId}", "Order material", "Issue material to an order, return it and receive output.")
            .Operation("Issue", "Press Issue, pick the lot and quantity.")
            .Operation("Return", "Press Return for unused material.")
            .Operation("Receive output", "Press Receive output to put finished goods into stock with a lot.")
            .Operation("Genealogy", "Press Genealogy to see used lots.")
            .Example($"PO-1001 needs 1250 KG of {DemoDataSet.SteelBarMaterialCode}; issue 1250 KG from lot L-2026-001.")
            .Build();

        yield return HelpTopicBuilder.For("/traceability", "Traceability", "Follow a lot, serial number or order backward (what went in) or forward (where it went) and analyse a recall.")
            .Operation("Trace", "Type a lot, serial or order and press Search, then Open.")
            .Operation("Recall", "Choose forward trace and press Block all affected after checking the list.")
            .Example("Forward trace of steel lot L-2026-001 lists pump lots and customer shipments to be blocked.")
            .Build();
    }
}
