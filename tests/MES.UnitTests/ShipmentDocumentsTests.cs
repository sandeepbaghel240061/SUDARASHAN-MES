using MES.Domain.Shipping;
using MES.Shipping;

namespace MES.UnitTests;

public class ShipmentDocumentsTests
{
    private static ShipmentDto ShipmentWithNestedUnits(string carrier)
    {
        var carton = new PackUnitDto(
            Guid.NewGuid(), "HU-2", PackUnitKind.Carton, PackUnitStatus.Closed, null, null, 0, ["SN-1", "SN-2"], [], 2);
        var pallet = new PackUnitDto(
            Guid.NewGuid(), "HU-1", PackUnitKind.Pallet, PackUnitStatus.Closed, null, null, 0, [], [carton], 2);
        return new ShipmentDto(
            Guid.NewGuid(), "SH-1", ShipmentStatus.Shipped, "CUST-1", carrier, "SO-1", "TRK-9", DateTimeOffset.UtcNow, "someone", 2, [pallet]);
    }

    [Fact]
    public void The_notice_lists_every_handling_unit_with_its_parent()
    {
        var notice = ShipmentDocuments.BuildNotice(ShipmentWithNestedUnits("DHL"));

        notice.Lines.Count.ShouldBe(2);
        notice.Lines[0].PackUnitNumber.ShouldBe("HU-1");
        notice.Lines[0].ParentPackUnitNumber.ShouldBeNull();
        notice.Lines[1].PackUnitNumber.ShouldBe("HU-2");
        notice.Lines[1].ParentPackUnitNumber.ShouldBe("HU-1");
        notice.Lines[1].SerialNumbers.ShouldBe(["SN-1", "SN-2"]);
        notice.TrackingNumber.ShouldBe("TRK-9");
    }

    [Fact]
    public void The_delivery_note_encodes_values_so_markup_in_data_cannot_run()
    {
        var html = ShipmentDocuments.BuildDeliveryNoteHtml(ShipmentWithNestedUnits("<script>alert(1)</script>"));

        html.ShouldNotContain("<script>alert(1)</script>");
        html.ShouldContain("&lt;script&gt;");
        html.ShouldContain("SN-1, SN-2");
    }
}
