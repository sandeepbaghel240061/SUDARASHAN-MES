using MES.Domain.Common;
using MES.Domain.Quality;

namespace MES.UnitTests.Quality;

public class SamplingAndPlanTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static SamplingPlan LotSizeTable()
    {
        var plan = new SamplingPlan("GEN-II-AQL1", "General level II, AQL 1.0", SamplingMethod.LotSizeTable, null, null, 0, null);
        plan.ReplaceRows(
        [
            new SamplingPlanRowData(2, 8, 2, 0),
            new SamplingPlanRowData(9, 15, 3, 0),
            new SamplingPlanRowData(16, 25, 5, 0),
            new SamplingPlanRowData(26, 50, 8, 0),
            new SamplingPlanRowData(51, null, 13, 1),
        ]);
        return plan;
    }

    [Fact]
    public void A_fixed_sample_never_exceeds_the_lot()
    {
        var plan = new SamplingPlan("FIX5", "Five pieces", SamplingMethod.FixedSampleSize, 5, null, 1, null);

        plan.Determine(100).ShouldBe(new SampleSpecification(5, 1));
        plan.Determine(3).ShouldBe(new SampleSpecification(3, 1));
        plan.Determine(1).ShouldBe(new SampleSpecification(1, 0));
        plan.Determine(100).RejectionNumber.ShouldBe(2);
    }

    [Fact]
    public void A_percentage_sample_rounds_up_and_a_full_inspection_takes_every_unit()
    {
        var percentage = new SamplingPlan("P10", "Ten percent", SamplingMethod.Percentage, null, 10, 0, null);
        var full = new SamplingPlan("ALL", "Every unit", SamplingMethod.FullInspection, null, null, 0, null);

        percentage.Determine(25).SampleSize.ShouldBe(3);
        percentage.Determine(2).SampleSize.ShouldBe(1);
        full.Determine(12.5m).SampleSize.ShouldBe(13);
    }

    [Theory]
    [InlineData(5, 2, 0)]
    [InlineData(40, 8, 0)]
    [InlineData(50, 8, 0)]
    [InlineData(51, 13, 1)]
    [InlineData(10000, 13, 1)]
    public void A_lot_size_table_picks_the_matching_row(int lotQuantity, int sampleSize, int acceptanceNumber)
    {
        LotSizeTable().Determine(lotQuantity).ShouldBe(new SampleSpecification(sampleSize, acceptanceNumber));
    }

    [Fact]
    public void A_lot_size_without_a_row_is_reported()
    {
        Should.Throw<DomainException>(() => LotSizeTable().Determine(1));
    }

    [Fact]
    public void Lot_size_rows_must_not_overlap_and_only_the_last_may_be_open()
    {
        var plan = new SamplingPlan("T", "Table", SamplingMethod.LotSizeTable, null, null, 0, null);

        Should.Throw<DomainException>(() => plan.ReplaceRows([new(1, 10, 2, 0), new(10, null, 3, 0)]));
        Should.Throw<DomainException>(() => plan.ReplaceRows([new(1, null, 2, 0), new(11, null, 3, 0)]));
        Should.Throw<DomainException>(() => plan.ReplaceRows([new(1, 10, 2, 2)]));
        Should.Throw<DomainException>(() => plan.ReplaceRows([new(1, 10, 0, 0)]));
    }

    private static InspectionCharacteristicData Diameter(DefectSeverity severity = DefectSeverity.Major)
    {
        return new InspectionCharacteristicData(
            null,
            "Diameter",
            CharacteristicType.Variable,
            10m,
            9.9m,
            10.1m,
            null,
            null,
            severity,
            true,
            true,
            "Micrometer",
            null);
    }

    [Fact]
    public void Specification_limits_must_surround_the_nominal_value()
    {
        Should.Throw<DomainException>(() => SpecificationLimits.Validate(CharacteristicType.Variable, 10, 10.2m, 10.5m));
        Should.Throw<DomainException>(() => SpecificationLimits.Validate(CharacteristicType.Variable, null, 11, 10));
        SpecificationLimits.IsWithin(10.1m, 9.9m, 10.1m).ShouldBeTrue();
        SpecificationLimits.IsWithin(10.11m, 9.9m, 10.1m).ShouldBeFalse();
        SpecificationLimits.IsWithin(99m, null, null).ShouldBeTrue();
    }

    [Fact]
    public void A_plan_is_released_by_someone_else_and_is_then_frozen()
    {
        var plan = new InspectionPlan("IP-SHAFT", 1, "Shaft incoming", InspectionType.Incoming, Guid.NewGuid(), null, null, null, "planner");

        Should.Throw<DomainException>(() => plan.Release(Now, "qa"));
        plan.AddCharacteristic(Diameter(), "planner");
        plan.Characteristics.Single().Sequence.ShouldBe(10);

        Should.Throw<DomainException>(() => plan.Release(Now, "PLANNER"));
        plan.Release(Now, "qa");

        plan.Status.ShouldBe(InspectionPlanStatus.Released);
        plan.ReleasedBy.ShouldBe("qa");
        Should.Throw<DomainException>(() => plan.AddCharacteristic(Diameter(), "planner"));
    }

    [Fact]
    public void A_new_version_copies_the_characteristics_as_a_draft()
    {
        var plan = new InspectionPlan("IP-SHAFT", 1, "Shaft incoming", InspectionType.Incoming, Guid.NewGuid(), null, null, null, "planner");
        plan.AddCharacteristic(Diameter(), "planner");
        plan.Release(Now, "qa");

        var nextVersion = plan.NewVersion(2, "planner");

        nextVersion.PlanVersion.ShouldBe(2);
        nextVersion.Status.ShouldBe(InspectionPlanStatus.Draft);
        nextVersion.Characteristics.Single().Name.ShouldBe("Diameter");
        Should.Throw<DomainException>(() => plan.NewVersion(1, "planner"));
    }

    [Fact]
    public void Only_incoming_plans_can_be_limited_to_a_supplier()
    {
        Should.Throw<DomainException>(() => new InspectionPlan(
            "IP-FINAL", 1, "Final", InspectionType.Final, Guid.NewGuid(), Guid.NewGuid(), null, null, "planner"));
    }
}
