using MES.Domain.Common;
using MES.Domain.Electronics;

namespace MES.UnitTests.Industry;

public class ElectronicsDomainTests
{
    private static readonly DateTimeOffset Start = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static MoistureSensitiveItem NewReel(MoistureSensitivityLevel level, decimal? labelHours = null)
    {
        return new MoistureSensitiveItem("REEL-1", "BGA reel", null, null, level, labelHours, null, "Dry cabinet");
    }

    // ---- moisture sensitive parts ---------------------------------------------------------------

    [Theory]
    [InlineData(MoistureSensitivityLevel.Level2, 8760)]
    [InlineData(MoistureSensitivityLevel.Level2A, 672)]
    [InlineData(MoistureSensitivityLevel.Level3, 168)]
    [InlineData(MoistureSensitivityLevel.Level4, 72)]
    [InlineData(MoistureSensitivityLevel.Level5, 48)]
    [InlineData(MoistureSensitivityLevel.Level5A, 24)]
    public void Each_level_has_its_standard_floor_life(MoistureSensitivityLevel level, int expectedHours)
    {
        NewReel(level).FloorLifeHours.ShouldBe(expectedHours);
    }

    [Fact]
    public void Level_one_has_no_limit_and_level_six_needs_the_time_from_the_bag_label()
    {
        NewReel(MoistureSensitivityLevel.Level1).RemainingHoursAt(Start).ShouldBeNull();
        Should.Throw<DomainException>(() => NewReel(MoistureSensitivityLevel.Level6));
        NewReel(MoistureSensitivityLevel.Level6, 6).FloorLifeHours.ShouldBe(6);
    }

    [Fact]
    public void The_clock_runs_only_while_the_package_is_out_of_its_bag()
    {
        var reel = NewReel(MoistureSensitivityLevel.Level3);
        reel.RemainingHoursAt(Start).ShouldBe(168);

        reel.Expose(Start);
        reel.RemainingHoursAt(Start.AddHours(10)).ShouldBe(158);

        reel.StoreDry(Start.AddHours(10), "Dry cabinet 2");
        reel.RemainingHoursAt(Start.AddHours(100)).ShouldBe(158);

        reel.Expose(Start.AddHours(100));
        reel.RemainingHoursAt(Start.AddHours(120)).ShouldBe(138);
    }

    [Fact]
    public void A_package_whose_floor_life_is_used_up_cannot_be_used_or_reopened_until_it_is_baked()
    {
        var reel = NewReel(MoistureSensitivityLevel.Level4);
        reel.Expose(Start);

        reel.IsOutOfFloorLife(Start.AddHours(73)).ShouldBeTrue();
        reel.ReasonNotUsable(Start.AddHours(73)).ShouldNotBeNull();
        Should.Throw<DomainException>(() => reel.EnsureUsable(Start.AddHours(73)));

        reel.StoreDry(Start.AddHours(73), null);
        Should.Throw<DomainException>(() => reel.Expose(Start.AddHours(80)));

        reel.Bake(Start.AddHours(90), 24, 125);
        reel.Expose(Start.AddHours(120));

        reel.RemainingHoursAt(Start.AddHours(120)).ShouldBe(72);
        reel.BakeCount.ShouldBe(1);
        reel.EnsureUsable(Start.AddHours(121));
    }

    [Fact]
    public void A_short_bake_does_not_reset_the_floor_life_and_the_temperature_is_checked()
    {
        var reel = NewReel(MoistureSensitivityLevel.Level3);

        Should.Throw<DomainException>(() => reel.Bake(Start, 4, 125));
        Should.Throw<DomainException>(() => reel.Bake(Start, 24, 200));
    }

    [Fact]
    public void A_package_that_is_not_opened_cannot_be_fed_to_a_line_and_finished_packages_stay_finished()
    {
        var reel = NewReel(MoistureSensitivityLevel.Level3);

        Should.Throw<DomainException>(() => reel.EnsureUsable(Start));

        reel.Expose(Start);
        reel.EnsureUsable(Start.AddHours(1));
        reel.Scrap("Humidity indicator pink");

        reel.Status.ShouldBe(MoistureItemStatus.Scrapped);
        Should.Throw<DomainException>(() => reel.Expose(Start.AddHours(2)));
        Should.Throw<DomainException>(() => reel.Consume());
    }

    [Fact]
    public void A_level_six_package_must_be_baked_before_it_is_opened()
    {
        var reel = NewReel(MoistureSensitivityLevel.Level6, 6);

        Should.Throw<DomainException>(() => reel.Expose(Start));

        reel.Bake(Start, 24, 125);
        reel.Expose(Start.AddHours(25));
        reel.RemainingHoursAt(Start.AddHours(28)).ShouldBe(3);
    }

    // ---- solder paste ---------------------------------------------------------------------------

    private static SolderPasteJar NewJar(DateOnly? expiry = null)
    {
        return new SolderPasteJar(
            "PASTE-1", null, null, "SL-9", expiry ?? new DateOnly(2026, 12, 31), 4, 72, 24, "Refrigerator");
    }

    [Fact]
    public void Paste_cannot_be_opened_before_it_has_warmed_up()
    {
        var jar = NewJar();

        Should.Throw<DomainException>(() => jar.Open(Start, "operator", "SMT-1")).Message.ShouldContain("refrigerator");

        jar.StartThaw(Start);
        jar.ReadyAtUtc.ShouldBe(Start.AddHours(4));
        Should.Throw<DomainException>(() => jar.Open(Start.AddHours(3), "operator", "SMT-1")).Message.ShouldContain("warm up");

        jar.Open(Start.AddHours(4), "operator", "SMT-1");

        jar.Status.ShouldBe(SolderPasteStatus.InUse);
        jar.OpenedBy.ShouldBe("operator");
    }

    [Fact]
    public void Paste_expires_by_date_by_time_out_of_the_refrigerator_and_by_time_in_use()
    {
        var expired = NewJar(new DateOnly(2026, 5, 31));
        Should.Throw<DomainException>(() => expired.StartThaw(Start)).Message.ShouldContain("expired");

        var jar = NewJar();
        jar.StartThaw(Start);
        jar.Open(Start.AddHours(5), "operator", null);

        // 24 hours on the stencil is shorter than the 72 hours out of the refrigerator.
        jar.MustBeUsedBeforeUtc.ShouldBe(Start.AddHours(29));
        jar.EnsureUsable(Start.AddHours(28));
        Should.Throw<DomainException>(() => jar.EnsureUsable(Start.AddHours(30)));
    }

    [Fact]
    public void Paste_taken_out_is_never_put_back_and_finished_jars_stay_finished()
    {
        var jar = NewJar();
        jar.StartThaw(Start);

        Should.Throw<DomainException>(() => jar.StartThaw(Start.AddHours(1)));

        jar.Discard("Warmed up and not used");
        jar.Status.ShouldBe(SolderPasteStatus.Discarded);
        Should.Throw<DomainException>(() => jar.Discard("again"));
        Should.Throw<DomainException>(() => jar.Consume());
    }

    [Fact]
    public void The_limits_of_a_jar_must_make_sense()
    {
        Should.Throw<DomainException>(() => new SolderPasteJar("P", null, null, null, new DateOnly(2026, 12, 31), 80, 72, 24, null));
        Should.Throw<DomainException>(() => new SolderPasteJar("P", null, null, null, new DateOnly(2026, 12, 31), 4, 0, 24, null));
    }
}
