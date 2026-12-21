using MES.Domain.Common;
using MES.Domain.Inventory;

namespace MES.UnitTests.Inventory;

public class InventoryDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Steel = Guid.NewGuid();

    private static MaterialLot ReceivedLot(bool release = false, DateOnly? expiresOn = null)
    {
        return MaterialLot.Receive(
            "lot-1",
            Steel,
            null,
            "SUP-77",
            "DN-1",
            new DateOnly(2026, 5, 1),
            expiresOn,
            release,
            null,
            Now,
            "clerk");
    }

    [Fact]
    public void A_received_lot_starts_in_quarantine_and_is_not_usable_until_released()
    {
        var lot = ReceivedLot();

        lot.LotNumber.ShouldBe("LOT-1");
        lot.Status.ShouldBe(LotStatus.Quarantine);
        lot.IsUsable(new DateOnly(2026, 6, 1)).ShouldBeFalse();

        lot.ChangeStatus(LotStatus.Released, "Incoming inspection passed", Now, "qa");

        lot.IsUsable(new DateOnly(2026, 6, 1)).ShouldBeTrue();
        lot.StatusChangedBy.ShouldBe("qa");
    }

    [Fact]
    public void Lot_status_changes_follow_the_rules_and_need_a_reason()
    {
        var lot = ReceivedLot(release: true);

        Should.Throw<DomainException>(() => lot.ChangeStatus(LotStatus.Blocked, " ", Now, "qa"));
        lot.ChangeStatus(LotStatus.Blocked, "Supplier recall R-12", Now, "qa");
        lot.ChangeStatus(LotStatus.Rejected, "Confirmed defect", Now, "qa");

        Should.Throw<DomainException>(() => lot.ChangeStatus(LotStatus.Released, "Try again", Now, "qa"))
            .Message.ShouldContain("cannot move from Rejected");
    }

    [Fact]
    public void A_lot_past_its_expiry_date_is_not_usable_and_expires_in_housekeeping()
    {
        var lot = ReceivedLot(release: true, expiresOn: new DateOnly(2026, 5, 31));

        lot.IsUsable(new DateOnly(2026, 5, 31)).ShouldBeTrue();
        lot.IsUsable(new DateOnly(2026, 6, 1)).ShouldBeFalse();

        lot.ExpireIfDue(Now).ShouldBeTrue();
        lot.Status.ShouldBe(LotStatus.Expired);
        lot.ExpireIfDue(Now).ShouldBeFalse();
        Should.Throw<DomainException>(() => lot.ChangeStatus(LotStatus.Released, "Retest", Now, "qa"));
    }

    [Fact]
    public void An_expired_lot_cannot_be_released_even_from_blocked()
    {
        var lot = ReceivedLot(release: true, expiresOn: new DateOnly(2026, 5, 15));
        lot.ChangeStatus(LotStatus.Blocked, "Hold", Now, "qa");

        Should.Throw<DomainException>(() => lot.ChangeStatus(LotStatus.Released, "Release", Now, "qa"))
            .Message.ShouldContain("expired");
    }

    [Fact]
    public void A_produced_lot_needs_its_order()
    {
        Should.Throw<DomainException>(() => MaterialLot.Produce(
            "PO-1",
            Steel,
            Guid.Empty,
            new DateOnly(2026, 6, 1),
            null,
            false,
            null,
            Now,
            "op"));
        var lot = MaterialLot.Produce("PO-1", Steel, Guid.NewGuid(), new DateOnly(2026, 6, 1), null, true, null, Now, "op");
        lot.Origin.ShouldBe(LotOrigin.Produced);
        lot.Status.ShouldBe(LotStatus.Released);
    }

    [Fact]
    public void Stock_balances_never_go_negative()
    {
        var balance = new StockBalance(Steel, null, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        balance.Add(10, Now);
        balance.Remove(4, Now);

        balance.Quantity.ShouldBe(6);
        Should.Throw<DomainException>(() => balance.Remove(7, Now)).Message.ShouldContain("Only 6");
        Should.Throw<DomainException>(() => balance.Add(0, Now));
    }

    [Fact]
    public void Movements_check_their_locations_and_order()
    {
        var location = Guid.NewGuid();
        var unit = Guid.NewGuid();

        Should.Throw<DomainException>(() => new InventoryMovement(
            new MovementData(MovementType.Transfer, Steel, null, null, location, location, 1, unit),
            Guid.NewGuid(),
            Now,
            "clerk"));
        Should.Throw<DomainException>(() => new InventoryMovement(
            new MovementData(MovementType.IssueToOrder, Steel, null, null, location, null, 1, unit),
            Guid.NewGuid(),
            Now,
            "clerk")).Message.ShouldContain("production order");
        Should.Throw<DomainException>(() => new InventoryMovement(
            new MovementData(MovementType.GoodsReceipt, Steel, null, null, null, null, 1, unit),
            Guid.NewGuid(),
            Now,
            "clerk")).Message.ShouldContain("target location");

        var receipt = new InventoryMovement(
            new MovementData(MovementType.GoodsReceipt, Steel, null, null, location, location, 5, unit),
            Guid.NewGuid(),
            Now,
            "clerk");
        receipt.FromLocationId.ShouldBeNull();
        receipt.ToLocationId.ShouldBe(location);
    }

    [Fact]
    public void Serial_numbers_move_through_stock_order_and_scrap()
    {
        var store = Guid.NewGuid();
        var lineSide = Guid.NewGuid();
        var order = Guid.NewGuid();
        var serialUnit = new SerialUnit("sn-001", Steel, null, store, null, Now);

        serialUnit.MoveTo(lineSide, Now);
        serialUnit.Block("Suspect");
        Should.Throw<DomainException>(() => serialUnit.IssueTo(order, Now)).Message.ShouldContain("blocked");
        serialUnit.Unblock("Checked");
        serialUnit.IssueTo(order, Now);

        serialUnit.Status.ShouldBe(SerialStatus.Consumed);
        serialUnit.StorageLocationId.ShouldBeNull();
        Should.Throw<DomainException>(() => serialUnit.ReturnFrom(Guid.NewGuid(), store, Now));
        serialUnit.ReturnFrom(order, store, Now);
        serialUnit.Scrap("Dropped", Now);
        serialUnit.Status.ShouldBe(SerialStatus.Scrapped);
        Should.Throw<DomainException>(() => serialUnit.MoveTo(store, Now));
    }

    [Fact]
    public void Genealogy_links_keep_the_net_consumption()
    {
        var link = new GenealogyLink(Guid.NewGuid(), Guid.NewGuid(), Steel, Guid.NewGuid(), null, Guid.NewGuid(), Now);
        link.AddConsumption(5, Now);
        link.AddConsumption(3, Now);
        link.RemoveConsumption(2, Now);

        link.Quantity.ShouldBe(6);
        Should.Throw<DomainException>(() => link.RemoveConsumption(7, Now));
    }

    [Fact]
    public void Picking_takes_the_earliest_expiry_first_then_the_oldest_lot()
    {
        var oldLotWithoutExpiry = new PickCandidate(Guid.NewGuid(), Guid.NewGuid(), 50, null, Now.AddDays(-30));
        var lotExpiringLate = new PickCandidate(Guid.NewGuid(), Guid.NewGuid(), 10, new DateOnly(2026, 12, 1), Now);
        var lotExpiringSoon = new PickCandidate(Guid.NewGuid(), Guid.NewGuid(), 4, new DateOnly(2026, 7, 1), Now);

        var result = StockPicking.FirstExpiryFirstOut([oldLotWithoutExpiry, lotExpiringLate, lotExpiringSoon], 20);

        result.IsComplete.ShouldBeTrue();
        result.Picks.Select(pick => (pick.BalanceId, pick.Quantity)).ShouldBe(
        [
            (lotExpiringSoon.BalanceId, 4m),
            (lotExpiringLate.BalanceId, 10m),
            (oldLotWithoutExpiry.BalanceId, 6m),
        ]);
    }

    [Fact]
    public void Picking_reports_what_it_could_not_cover()
    {
        var candidate = new PickCandidate(Guid.NewGuid(), null, 3, null, Now);

        var result = StockPicking.FirstExpiryFirstOut([candidate], 5);

        result.IsComplete.ShouldBeFalse();
        result.ShortQuantity.ShouldBe(2);
        result.Picks.Single().Quantity.ShouldBe(3);
    }
}
