using MES.Domain.Common;
using MES.Domain.Energy;

namespace MES.UnitTests.Energy;

public class EnergyMeterTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 6, 0, 0, TimeSpan.Zero);

    private static EnergyMeter NewMeter() => new("EL-1", "Hall 1 electricity", EnergyType.Electricity, "kwh", null, null);

    [Fact]
    public void The_first_reading_is_the_baseline_and_later_readings_give_the_difference()
    {
        var meter = NewMeter();
        meter.RecordReading(1000, Start, false, null, "op").Consumption.ShouldBe(0m);
        var second = meter.RecordReading(1250.5m, Start.AddHours(8), false, "po-1", "op");
        second.Consumption.ShouldBe(250.5m);
        second.ProductionOrderNumber.ShouldBe("PO-1");
        meter.UomCode.ShouldBe("KWH");
    }

    [Fact]
    public void A_lower_value_is_refused_unless_the_meter_was_replaced()
    {
        var meter = NewMeter();
        meter.RecordReading(1000, Start, false, null, "op");
        Should.Throw<DomainException>(() => meter.RecordReading(50, Start.AddHours(1), false, null, "op"));
        meter.RecordReading(50, Start.AddHours(1), true, null, "op").Consumption.ShouldBe(50m);
    }

    [Fact]
    public void Readings_must_be_in_time_order_and_an_inactive_meter_takes_none()
    {
        var meter = NewMeter();
        meter.RecordReading(10, Start, false, null, "op");
        Should.Throw<DomainException>(() => meter.RecordReading(20, Start, false, null, "op"));
        Should.Throw<DomainException>(() => meter.RecordReading(-1, Start.AddHours(1), false, null, "op"));
        meter.Deactivate();
        Should.Throw<DomainException>(() => meter.RecordReading(20, Start.AddHours(2), false, null, "op"));
    }

    [Fact]
    public void An_emission_factor_must_not_be_negative()
    {
        Should.Throw<DomainException>(() => new EmissionFactor(EnergyType.Electricity, "KWH", -1, Start, null));
        new EmissionFactor(EnergyType.Electricity, "kwh", 0.4m, Start, "grid").UomCode.ShouldBe("KWH");
    }
}
