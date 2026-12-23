using MES.Domain.Common;
using MES.Domain.Machines;

namespace MES.UnitTests.Machines;

public sealed class MachineDomainTests
{
    [Theory]
    [InlineData("holding:100", ModbusTable.HoldingRegister, 100)]
    [InlineData("coil:0", ModbusTable.Coil, 0)]
    [InlineData(" Input : 7 ", ModbusTable.InputRegister, 7)]
    [InlineData("discrete:65535", ModbusTable.DiscreteInput, 65535)]
    public void Modbus_addresses_are_parsed(string text, ModbusTable table, int offset)
    {
        var address = ModbusAddress.Parse(text);

        address.Table.ShouldBe(table);
        address.Offset.ShouldBe((ushort)offset);
    }

    [Theory]
    [InlineData("100")]
    [InlineData("register:1")]
    [InlineData("holding:70000")]
    [InlineData("holding:-1")]
    public void Invalid_modbus_addresses_are_rejected(string text)
    {
        Should.Throw<DomainException>(() => ModbusAddress.Parse(text));
    }

    [Fact]
    public void Writing_to_an_input_register_is_rejected()
    {
        Should.Throw<DomainException>(
            () => TagAddress.Validate(MachineProtocol.ModbusTcp, "input:5", TagDataType.Int16, TagAccess.ReadWrite));
    }

    [Fact]
    public void A_coil_must_be_boolean()
    {
        Should.Throw<DomainException>(
            () => TagAddress.Validate(MachineProtocol.ModbusTcp, "coil:5", TagDataType.Int16, TagAccess.Read));
    }

    [Fact]
    public void Simulator_addresses_must_name_a_known_signal()
    {
        Should.Throw<DomainException>(
            () => TagAddress.Validate(MachineProtocol.Simulator, "pressure", TagDataType.Float32, TagAccess.Read));
        TagAddress.Validate(MachineProtocol.Simulator, "good-count", TagDataType.Int32, TagAccess.Read).ShouldBe("good-count");
    }

    [Fact]
    public void Planned_protocols_cannot_be_configured()
    {
        ProtocolCatalog.Describe(MachineProtocol.ModbusTcp).IsImplemented.ShouldBeTrue();
        ProtocolCatalog.Describe(MachineProtocol.SecsGem).IsImplemented.ShouldBeFalse();
    }

    [Fact]
    public void Oee_is_availability_times_performance_times_quality()
    {
        // 480 planned minutes, 48 down, ideal 60 s per part, 380 good + 20 scrap.
        var result = OverallEquipmentEffectiveness.Calculate(480, 48, 60, 380, 20);

        result.Availability.ShouldBe(0.9, 0.0001);
        result.Performance.ShouldBe(400.0 / 432.0, 0.0001);
        result.Quality.ShouldBe(0.95, 0.0001);
        result.Oee.ShouldBe(0.9 * (400.0 / 432.0) * 0.95, 0.0001);
    }

    [Fact]
    public void Oee_performance_is_capped_at_one()
    {
        var result = OverallEquipmentEffectiveness.Calculate(60, 0, 60, 100, 0);

        result.Performance.ShouldBe(1.0);
    }

    [Fact]
    public void Oee_from_ideal_minutes_sums_products_with_different_cycle_times()
    {
        // 480 observed minutes, 48 down. Ideal time 400 minutes in total over two products. 380 good + 20 scrap.
        var result = OverallEquipmentEffectiveness.CalculateFromIdealMinutes(480, 48, 400, 380, 20);

        result.Availability.ShouldBe(0.9, 0.0001);
        result.Performance.ShouldBe(400.0 / 432.0, 0.0001);
        result.Quality.ShouldBe(0.95, 0.0001);
    }

    [Fact]
    public void Oee_from_ideal_minutes_without_output_has_full_quality_and_performance()
    {
        var result = OverallEquipmentEffectiveness.CalculateFromIdealMinutes(100, 10, 0, 0, 0);

        result.Performance.ShouldBe(1.0);
        result.Quality.ShouldBe(1.0);
    }

    [Fact]
    public void Andon_escalation_uses_plant_rules_over_general_rules_and_stops_when_acknowledged()
    {
        var plantId = Guid.NewGuid();
        var raisedAt = new DateTimeOffset(2026, 12, 17, 8, 0, 0, TimeSpan.Zero);
        var call = new AndonCall(
            "AN-000001",
            new AndonLocation(plantId, null, null, null),
            AndonCategory.Maintenance,
            AndonSource.Operator,
            "Spindle noise",
            "operator1",
            raisedAt);
        var rules = new List<AndonEscalationRule>
        {
            new(null, AndonCategory.Maintenance, 1, 0, "MaintenanceTechnician", false),
            new(null, AndonCategory.Maintenance, 2, 5, "ProductionSupervisor", false),
            new(plantId, AndonCategory.Maintenance, 2, 3, "TeamLeader", false),
            new(null, AndonCategory.Maintenance, 3, 15, "PlantManager", true),
            new(null, AndonCategory.Quality, 1, 0, "QualityManager", false),
        };

        var applicable = AndonEscalationPolicy.RulesFor(call, rules);
        applicable.Count.ShouldBe(3);
        applicable[1].RoleName.ShouldBe("TeamLeader");

        var dueAfterFourMinutes = AndonEscalationPolicy.DueRules(call, rules, raisedAt.AddMinutes(4));
        dueAfterFourMinutes.Count.ShouldBe(2);

        call.EscalateTo(2, raisedAt.AddMinutes(4));
        var dueAfterTenMinutes = AndonEscalationPolicy.DueRules(call, rules, raisedAt.AddMinutes(10));
        dueAfterTenMinutes.Count.ShouldBe(0);

        call.Acknowledge("maintenance1", raisedAt.AddMinutes(11));
        var dueAfterAnHour = AndonEscalationPolicy.DueRules(call, rules, raisedAt.AddMinutes(60));
        dueAfterAnHour.ShouldBeEmpty();
    }
}
