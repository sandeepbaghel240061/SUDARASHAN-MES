using MES.Domain.Common;
using MES.Domain.Quality;

namespace MES.UnitTests.Quality;

public class InspectionAndCapaTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static InspectionCharacteristicData Characteristic(
        string name,
        CharacteristicType type,
        DefectSeverity severity = DefectSeverity.Major,
        bool isMandatory = true)
    {
        var isVariable = type == CharacteristicType.Variable;
        return new InspectionCharacteristicData(
            null,
            name,
            type,
            isVariable ? 10m : null,
            isVariable ? 9.9m : null,
            isVariable ? 10.1m : null,
            null,
            null,
            severity,
            isMandatory,
            false,
            null,
            null);
    }

    private static InspectionLot NewInspectionLot(params PlannedCharacteristic[] characteristics)
    {
        var subject = new InspectionLotSubject(
            InspectionType.Incoming,
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            null,
            null,
            100,
            null,
            "DN-4711");
        return new InspectionLot("IL-2026-00001", subject, Guid.NewGuid(), "IP-SHAFT", 1, characteristics, Now, "receiving");
    }

    [Fact]
    public void Passing_results_allow_acceptance()
    {
        var inspectionLot = NewInspectionLot(
            new PlannedCharacteristic(null, Characteristic("Diameter", CharacteristicType.Variable), new SampleSpecification(3, 0)),
            new PlannedCharacteristic(null, Characteristic("Surface", CharacteristicType.Visual), new SampleSpecification(5, 0)));
        var diameter = inspectionLot.Results.First(result => result.Name == "Diameter");
        var surface = inspectionLot.Results.First(result => result.Name == "Surface");

        Should.Throw<DomainException>(() => inspectionLot.Decide(UsageDecision.Accept, null, Now, "qa"));
        inspectionLot.RecordMeasurements(diameter.Id, [10.0m, 10.05m, 9.95m], null, null, Now, "inspector");
        inspectionLot.Status.ShouldBe(InspectionLotStatus.InProgress);
        inspectionLot.RecordAttribute(surface.Id, 5, 0, null, null, Now, "inspector");

        inspectionLot.Status.ShouldBe(InspectionLotStatus.ResultsRecorded);
        inspectionLot.Verdict.ShouldBe(InspectionVerdict.Pass);
        diameter.MeanValue.ShouldBe(10.0m);
        diameter.MinimumValue.ShouldBe(9.95m);

        inspectionLot.Decide(UsageDecision.Accept, null, Now, "qa");
        inspectionLot.Status.ShouldBe(InspectionLotStatus.Decided);
        inspectionLot.Decision.ShouldBe(UsageDecision.Accept);
        Should.Throw<DomainException>(() => inspectionLot.Cancel("too late"));
    }

    [Fact]
    public void A_failed_characteristic_must_be_rejected_or_accepted_with_a_deviation()
    {
        var inspectionLot = NewInspectionLot(
            new PlannedCharacteristic(null, Characteristic("Diameter", CharacteristicType.Variable), new SampleSpecification(2, 0)));
        var diameter = inspectionLot.Results.Single();

        inspectionLot.RecordMeasurements(diameter.Id, [10.0m, 10.3m], null, "one oversize", Now, "inspector");

        diameter.DefectiveCount.ShouldBe(1);
        diameter.Verdict.ShouldBe(InspectionVerdict.Fail);
        inspectionLot.Verdict.ShouldBe(InspectionVerdict.Fail);
        Should.Throw<DomainException>(() => inspectionLot.Decide(UsageDecision.Accept, null, Now, "qa"));
        Should.Throw<DomainException>(() => inspectionLot.Decide(UsageDecision.AcceptWithDeviation, " ", Now, "qa"));
        Should.Throw<DomainException>(() => inspectionLot.Decide(UsageDecision.Reject, null, Now, "qa"));

        inspectionLot.Decide(UsageDecision.Reject, "Diameter oversize", Now, "qa");

        inspectionLot.Decision.ShouldBe(UsageDecision.Reject);
        inspectionLot.DecisionReason.ShouldBe("Diameter oversize");
    }

    [Fact]
    public void Defectives_within_the_acceptance_number_still_pass()
    {
        var inspectionLot = NewInspectionLot(
            new PlannedCharacteristic(null, Characteristic("Burrs", CharacteristicType.Attribute), new SampleSpecification(13, 1)));
        var burrs = inspectionLot.Results.Single();

        inspectionLot.RecordAttribute(burrs.Id, 13, 1, null, null, Now, "inspector");

        burrs.Verdict.ShouldBe(InspectionVerdict.Pass);
    }

    [Fact]
    public void A_critical_characteristic_accepts_no_defect()
    {
        var inspectionLot = NewInspectionLot(
            new PlannedCharacteristic(
                null,
                Characteristic("Crack", CharacteristicType.Visual, DefectSeverity.Critical),
                new SampleSpecification(13, 2)));
        var crack = inspectionLot.Results.Single();

        crack.AcceptanceNumber.ShouldBe(0);
        inspectionLot.RecordAttribute(crack.Id, 13, 1, null, null, Now, "inspector");
        crack.Verdict.ShouldBe(InspectionVerdict.Fail);
    }

    [Fact]
    public void Results_need_the_full_sample_and_can_be_reset_with_a_reason()
    {
        var inspectionLot = NewInspectionLot(
            new PlannedCharacteristic(null, Characteristic("Diameter", CharacteristicType.Variable), new SampleSpecification(3, 0)));
        var diameter = inspectionLot.Results.Single();

        Should.Throw<DomainException>(() => inspectionLot.RecordMeasurements(diameter.Id, [10m], null, null, Now, "inspector"));
        Should.Throw<DomainException>(() => inspectionLot.RecordAttribute(diameter.Id, 3, 0, null, null, Now, "inspector"));
        inspectionLot.RecordMeasurements(diameter.Id, [10m, 10m, 10m], null, null, Now, "inspector");
        Should.Throw<DomainException>(() => inspectionLot.RecordMeasurements(diameter.Id, [10m, 10m, 10m], null, null, Now, "inspector"));
        Should.Throw<DomainException>(() => inspectionLot.ResetResult(diameter.Id, null, "inspector"));

        inspectionLot.ResetResult(diameter.Id, "Gauge not zeroed", "inspector");

        diameter.Verdict.ShouldBeNull();
        diameter.ResetCount.ShouldBe(1);
        inspectionLot.Verdict.ShouldBeNull();
    }

    [Fact]
    public void Optional_characteristics_do_not_block_acceptance()
    {
        var inspectionLot = NewInspectionLot(
            new PlannedCharacteristic(null, Characteristic("Diameter", CharacteristicType.Variable), new SampleSpecification(1, 0)),
            new PlannedCharacteristic(null, Characteristic("Colour", CharacteristicType.Visual, DefectSeverity.Minor, isMandatory: false), new SampleSpecification(1, 0)));
        var diameter = inspectionLot.Results.First(result => result.Name == "Diameter");

        inspectionLot.RecordMeasurements(diameter.Id, [10m], null, null, Now, "inspector");
        inspectionLot.Decide(UsageDecision.Accept, null, Now, "qa");

        inspectionLot.Decision.ShouldBe(UsageDecision.Accept);
    }

    private static Nonconformance NewNonconformance(DefectSeverity severity)
    {
        var data = new NonconformanceData(
            "Oversize diameter",
            null,
            NonconformanceSource.IncomingInspection,
            severity,
            null,
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            40,
            "Lot moved to the blocked area");
        return new Nonconformance("NC-2026-00001", data, Now, "inspector");
    }

    [Fact]
    public void A_minor_nonconformance_closes_after_its_disposition()
    {
        var nonconformance = NewNonconformance(DefectSeverity.Minor);

        nonconformance.RequiresCorrectiveAction.ShouldBeFalse();
        Should.Throw<DomainException>(() => nonconformance.Close("done", Now, "qa"));
        Should.Throw<DomainException>(() => nonconformance.Dispose(NonconformanceDisposition.Rework, null, Now, "qa"));
        nonconformance.Dispose(NonconformanceDisposition.Rework, "Regrind to size", Now, "qa");
        Should.Throw<DomainException>(() => nonconformance.Cancel("mistake", Now, "qa"));

        nonconformance.Close("Reworked and re-inspected", Now, "qa");

        nonconformance.Status.ShouldBe(NonconformanceStatus.Closed);
    }

    [Fact]
    public void A_major_nonconformance_needs_a_capa_before_closing()
    {
        var nonconformance = NewNonconformance(DefectSeverity.Major);
        nonconformance.Dispose(NonconformanceDisposition.ReturnToSupplier, "Return the lot", Now, "qa");

        Should.Throw<DomainException>(() => nonconformance.Close("Returned", Now, "qa"));
        nonconformance.LinkCorrectiveAction(Guid.NewGuid());
        nonconformance.Close("Returned", Now, "qa");

        nonconformance.Status.ShouldBe(NonconformanceStatus.Closed);
    }

    [Fact]
    public void A_nonconformance_on_a_lot_needs_the_material()
    {
        var data = new NonconformanceData(
            "Rust", null, NonconformanceSource.Other, DefectSeverity.Minor, null, null,
            null, Guid.NewGuid(), null, null, null, null, null, null, null, null, null);

        Should.Throw<DomainException>(() => new Nonconformance("NC-2026-00002", data, Now, "inspector"));
    }

    [Fact]
    public void A_capa_goes_through_the_eight_disciplines_and_is_verified_by_someone_else()
    {
        var capa = new CorrectiveAction(
            "CA-2026-00001",
            CorrectiveActionType.Corrective,
            "Oversize shafts from supplier",
            "NC-2026-00001",
            null,
            "engineer",
            new DateOnly(2026, 7, 1),
            Now,
            "qa");

        Should.Throw<DomainException>(() => capa.StartActions());
        capa.UpdateEightDisciplines(new EightDisciplinesData("engineer, qa", "Shafts 0.2 mm oversize", "Lot blocked", null, null));
        var rootCause = capa.AddRootCause(RootCauseMethod.FiveWhy, CauseCategory.Machine, "Worn grinding wheel", "Why 1\nWhy 2", false);
        Should.Throw<DomainException>(() => capa.StartActions());
        capa.SetRootCauseConfirmed(rootCause.Id, true);
        capa.StartActions();
        capa.Status.ShouldBe(CorrectiveActionStatus.ActionsInProgress);

        var containment = capa.AddAction(CapaActionType.Containment, "Sort stock", "store", null);
        capa.CompleteAction(containment.Id, "Sorted", Now, "store");
        Should.Throw<DomainException>(() => capa.RequestVerification());
        var corrective = capa.AddAction(CapaActionType.Corrective, "Dress wheel every shift", "supplier", null);
        Should.Throw<DomainException>(() => capa.RequestVerification());
        capa.CompleteAction(corrective.Id, "Work instruction updated", Now, "engineer");
        capa.RequestVerification();

        Should.Throw<DomainException>(() => capa.Verify(true, "No recurrence", Now, "engineer"));
        capa.Verify(false, "Still oversize in week 24", Now, "qa");
        capa.Status.ShouldBe(CorrectiveActionStatus.ActionsInProgress);

        capa.RequestVerification();
        capa.Verify(true, "Three deliveries in tolerance", Now, "qa");

        capa.Status.ShouldBe(CorrectiveActionStatus.Closed);
        capa.VerifiedBy.ShouldBe("qa");
        capa.EffectivenessEvidence!.ShouldContain("not effective");
        Should.Throw<DomainException>(() => capa.Cancel("no", Now));
    }

    [Fact]
    public void An_overdue_capa_is_flagged_until_it_is_closed()
    {
        var capa = new CorrectiveAction(
            "CA-2026-00002", CorrectiveActionType.Preventive, "Risk", null, null, "engineer", new DateOnly(2026, 5, 1), Now, "qa");

        capa.IsOverdue(new DateOnly(2026, 6, 1)).ShouldBeTrue();
        capa.IsOverdue(new DateOnly(2026, 4, 1)).ShouldBeFalse();
        capa.Cancel("Covered by CA-2026-00001", Now);
        capa.IsOverdue(new DateOnly(2026, 6, 1)).ShouldBeFalse();
    }
}
