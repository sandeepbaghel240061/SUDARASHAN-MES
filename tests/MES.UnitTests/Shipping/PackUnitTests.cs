using MES.Domain.Common;
using MES.Domain.Shipping;

namespace MES.UnitTests.Shipping;

public class PackUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_carton_holds_serials_once_and_closes_only_when_not_empty()
    {
        var carton = new PackUnit("HU-2026-00001", PackUnitKind.Carton, null);
        Should.Throw<DomainException>(() => carton.Close(false, Now));
        var serialId = Guid.NewGuid();
        carton.AddSerial(serialId, "SN-1", "PUMP");
        Should.Throw<DomainException>(() => carton.AddSerial(serialId, "SN-1", "PUMP"));
        carton.Close(false, Now);
        carton.Status.ShouldBe(PackUnitStatus.Closed);
        Should.Throw<DomainException>(() => carton.AddSerial(Guid.NewGuid(), "SN-2", "PUMP"));
        carton.Reopen();
        carton.RemoveSerial("SN-1");
        carton.Serials.Count.ShouldBe(0);
    }

    [Fact]
    public void Plain_quantity_is_for_one_material()
    {
        var carton = new PackUnit("HU-2026-00002", PackUnitKind.Carton, null);
        var materialId = Guid.NewGuid();
        carton.AddQuantity(materialId, "BOLT", 10);
        carton.AddQuantity(materialId, "BOLT", 5);
        carton.Quantity.ShouldBe(15);
        Should.Throw<DomainException>(() => carton.AddQuantity(Guid.NewGuid(), "NUT", 1));
        Should.Throw<DomainException>(() => carton.AddQuantity(materialId, "BOLT", 0));
    }

    [Fact]
    public void A_closed_unit_goes_on_a_pallet_then_a_shipment_and_cannot_be_changed_there()
    {
        var carton = new PackUnit("HU-2026-00003", PackUnitKind.Carton, null);
        carton.AddQuantity(Guid.NewGuid(), "BOLT", 1);
        Should.Throw<DomainException>(() => carton.PackInto(Guid.NewGuid()));
        carton.Close(false, Now);
        var palletId = Guid.NewGuid();
        carton.PackInto(palletId);
        Should.Throw<DomainException>(() => carton.AssignToShipment(Guid.NewGuid()));
        Should.Throw<DomainException>(() => carton.Reopen());
        Should.Throw<DomainException>(() => carton.Cancel());
        carton.Unpack();
        carton.AssignToShipment(Guid.NewGuid());
        carton.MarkShipped();
        carton.Status.ShouldBe(PackUnitStatus.Shipped);
    }

    [Fact]
    public void A_shipment_needs_units_and_ships_once()
    {
        var shipment = new Shipment("SHP-2026-00001", null, null, "DHL", "PO 4711");
        Should.Throw<DomainException>(() => shipment.Ship("T1", "store", Now, 0));
        shipment.Ship("T1", "store", Now, 2);
        shipment.Status.ShouldBe(ShipmentStatus.Shipped);
        Should.Throw<DomainException>(() => shipment.Ship("T2", "store", Now, 2));
        Should.Throw<DomainException>(() => shipment.Cancel());
    }
}
