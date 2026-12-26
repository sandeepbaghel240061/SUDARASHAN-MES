using MES.Domain.Common;
using MES.Domain.Dispensing;

namespace MES.UnitTests.Dispensing;

public class DispensingDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 8, 0, 0, TimeSpan.Zero);

    private static WeighingScale Scale() => new("SC-1", "Bench", "kg", capacity: 10m, resolution: 0.01m, calibrationIntervalDays: 30, location: null);

    [Fact]
    public void A_scale_that_was_never_calibrated_cannot_be_used()
    {
        Should.Throw<DomainException>(() => Scale().EnsureUsable(Now)).Message.ShouldContain("never been calibrated");
    }

    [Fact]
    public void A_scale_can_be_used_until_the_calibration_interval_has_passed()
    {
        var scale = Scale();
        scale.Calibrate(Now, "tech");
        scale.EnsureUsable(Now.AddDays(30));
        Should.Throw<DomainException>(() => scale.EnsureUsable(Now.AddDays(31))).Message.ShouldContain("calibration");
    }

    [Fact]
    public void A_switched_off_scale_is_refused()
    {
        var scale = Scale();
        scale.Calibrate(Now, "tech");
        scale.Deactivate();
        Should.Throw<DomainException>(() => scale.EnsureUsable(Now));
    }

    [Theory]
    [InlineData(6.5, 0.5, 6.0)]
    [InlineData(4.457, 0.5, 3.96)]
    [InlineData(10, 0, 10.0)]
    public void The_net_weight_is_gross_minus_tare_rounded_to_the_resolution(double gross, double tare, double expectedNet)
    {
        Scale().NetWeight((decimal)gross, (decimal)tare).ShouldBe((decimal)expectedNet);
    }

    [Theory]
    [InlineData(11, 0)]
    [InlineData(1, 2)]
    [InlineData(1, 1)]
    [InlineData(5, -1)]
    public void Impossible_weights_are_refused(double gross, double tare)
    {
        Should.Throw<DomainException>(() => Scale().NetWeight((decimal)gross, (decimal)tare));
    }

    [Fact]
    public void A_weighing_is_confirmed_by_someone_else_only_once()
    {
        var record = new DispensingRecord(Guid.NewGuid(), "BAT-1", Guid.NewGuid(), "FLOUR", Guid.NewGuid(), "SC-1", "LOT-1", 0.5m, 6.5m, 6m, "anna", Now);
        Should.Throw<DomainException>(() => record.Verify("ANNA", Now));
        record.Verify("ben", Now);
        record.IsVerified.ShouldBeTrue();
        Should.Throw<DomainException>(() => record.Verify("carl", Now));
    }
}
