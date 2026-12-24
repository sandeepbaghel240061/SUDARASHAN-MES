using MES.Domain.Common;
using MES.Domain.Kitting;

namespace MES.UnitTests.Kitting;

public class KitTests
{
    private static Kit NewKit()
    {
        var lines = new[]
        {
            new KitLineData(Guid.NewGuid(), 10, Guid.NewGuid(), "STEEL", "Steel bar", 10, "EA", IsLotControlled: true, ShortQuantityAtCreation: 0),
            new KitLineData(Guid.NewGuid(), 20, Guid.NewGuid(), "BOLT", "Bolt", 4, "EA", IsLotControlled: false, ShortQuantityAtCreation: 1),
        };
        return new Kit("KIT-2026-00001", Guid.NewGuid(), "PO-1", "STAGE-A", null, lines);
    }

    [Fact]
    public void A_kit_without_open_components_cannot_be_created()
    {
        Should.Throw<DomainException>(() => new Kit("KIT-2026-00002", Guid.NewGuid(), "PO-1", null, null, []));
    }

    [Fact]
    public void Picking_moves_the_kit_from_planned_to_picking_to_staged()
    {
        var kit = NewKit();
        kit.Status.ShouldBe(KitStatus.Planned);
        var steelLine = kit.Lines.Single(line => line.MaterialCode == "STEEL");
        var boltLine = kit.Lines.Single(line => line.MaterialCode == "BOLT");
        var location = Guid.NewGuid();

        kit.Pick(steelLine.Id, 6, location, Guid.NewGuid(), "LOT-1");
        kit.Status.ShouldBe(KitStatus.Picking);
        kit.IsComplete.ShouldBeFalse();
        Should.Throw<DomainException>(() => kit.MarkIssued(DateTimeOffset.UtcNow));

        kit.Pick(steelLine.Id, 4, location, steelLine.LotId, "LOT-1");
        kit.Pick(boltLine.Id, 4, location, null, null);
        kit.Status.ShouldBe(KitStatus.Staged);

        kit.MarkIssued(DateTimeOffset.UtcNow);
        kit.Status.ShouldBe(KitStatus.Issued);
        Should.Throw<DomainException>(() => kit.Cancel("too late"));
    }

    [Fact]
    public void Picks_are_checked_for_quantity_lot_and_source()
    {
        var kit = NewKit();
        var steelLine = kit.Lines.Single(line => line.MaterialCode == "STEEL");
        var location = Guid.NewGuid();
        Should.Throw<DomainException>(() => kit.Pick(steelLine.Id, 0, location, Guid.NewGuid(), "L"));
        Should.Throw<DomainException>(() => kit.Pick(steelLine.Id, 11, location, Guid.NewGuid(), "L"));
        Should.Throw<DomainException>(() => kit.Pick(steelLine.Id, 1, location, null, null));

        var lotId = Guid.NewGuid();
        kit.Pick(steelLine.Id, 1, location, lotId, "L");
        Should.Throw<DomainException>(() => kit.Pick(steelLine.Id, 1, Guid.NewGuid(), lotId, "L"));
        kit.ClearPick(steelLine.Id);
        kit.Status.ShouldBe(KitStatus.Planned);
        steelLine.PickedQuantity.ShouldBe(0);
    }

    [Fact]
    public void An_open_kit_can_be_cancelled_with_a_reason()
    {
        var kit = NewKit();
        Should.Throw<DomainException>(() => kit.Cancel(" "));
        kit.Cancel("Order cancelled");
        kit.Status.ShouldBe(KitStatus.Cancelled);
        Should.Throw<DomainException>(() => kit.Pick(kit.Lines[0].Id, 1, Guid.NewGuid(), Guid.NewGuid(), "L"));
    }
}
