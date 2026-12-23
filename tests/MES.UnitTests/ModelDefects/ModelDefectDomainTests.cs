using MES.Domain.Common;
using MES.Domain.ModelDefects;
using MES.Domain.Quality;

namespace MES.UnitTests.ModelDefects;

public class ModelDefectDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);

    private static ModelDefectData Data(decimal quantity = 1, string? marker = "0,1,0", string? reason = "machine") => new(
        Guid.NewGuid(), "HOUSING", marker, Guid.NewGuid(), "scratch", reason, DefectSeverity.Minor, quantity, "Found at final check",
        Now, ComponentTargetKind.BomComponent, "RM-STEEL", null, "PO-1", null, "LOT-1", null, "SN-1", null);

    [Fact]
    public void A_new_defect_is_open_and_codes_and_marker_are_normalized()
    {
        var defect = new ModelDefect("MDF-2026-00001", Data(marker: " 0 , 1.50 ,2 "), "inspector");

        defect.Status.ShouldBe(ModelDefectStatus.Open);
        defect.DefectTypeCode.ShouldBe("SCRATCH");
        defect.ReasonCode.ShouldBe("MACHINE");
        defect.MarkerPosition.ShouldBe("0,1.5,2");
        defect.ReportedBy.ShouldBe("inspector");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2_000_000)]
    public void The_quantity_must_be_positive_and_reasonable(int quantity)
    {
        Should.Throw<DomainException>(() => new ModelDefect("MDF-2026-00001", Data(quantity), "inspector"));
    }

    [Fact]
    public void A_marker_that_is_not_three_numbers_is_refused()
    {
        Should.Throw<DomainException>(() => new ModelDefect("MDF-2026-00001", Data(marker: "1,2"), "inspector"));
    }

    [Fact]
    public void A_defect_links_one_nonconformance_only_and_only_while_open()
    {
        var defect = new ModelDefect("MDF-2026-00001", Data(), "inspector");
        defect.LinkNonconformance(Guid.NewGuid(), "nc-2026-00001");

        defect.NonconformanceNumber.ShouldBe("NC-2026-00001");
        Should.Throw<DomainException>(() => defect.LinkNonconformance(Guid.NewGuid(), "NCR-2026-00002"));
    }

    [Fact]
    public void Resolving_needs_a_comment_and_a_closed_defect_cannot_change_again()
    {
        var defect = new ModelDefect("MDF-2026-00001", Data(), "inspector");
        Should.Throw<DomainException>(() => defect.Resolve(" ", Now, "boss"));

        defect.Resolve("Reworked", Now, "boss");

        defect.Status.ShouldBe(ModelDefectStatus.Resolved);
        Should.Throw<DomainException>(() => defect.Cancel("mistake", Now, "boss"));
        Should.Throw<DomainException>(() => defect.LinkNonconformance(Guid.NewGuid(), "NCR-1"));
    }

    [Fact]
    public void A_photo_must_not_be_empty_or_larger_than_the_limit()
    {
        Should.Throw<DomainException>(() => new ModelDefectPhoto(Guid.NewGuid(), "image/png", []));
        Should.Throw<DomainException>(() => new ModelDefectPhoto(Guid.NewGuid(), "image/png", new byte[ModelDefectPhoto.MaxBytes + 1]));
        new ModelDefectPhoto(Guid.NewGuid(), "image/png", new byte[10]).Bytes.Length.ShouldBe(10);
    }

    [Fact]
    public void A_mapping_normalizes_the_code_and_changing_the_target_makes_it_manual()
    {
        var mapping = new ModelComponentMapping(Guid.NewGuid(), "HOUSING", ComponentTargetKind.Operation, "rt-1/10", "Turn", ComponentMappingSource.AcceptedSuggestion, null);

        mapping.TargetCode.ShouldBe("RT-1/10");
        mapping.ChangeTarget("rt-1/20", "Mill", "changed");
        mapping.Source.ShouldBe(ComponentMappingSource.Manual);
        mapping.TargetCode.ShouldBe("RT-1/20");
    }
}
