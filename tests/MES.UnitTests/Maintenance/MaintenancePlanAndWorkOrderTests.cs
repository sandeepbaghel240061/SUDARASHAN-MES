using MES.Domain.Common;
using MES.Domain.Maintenance;

namespace MES.UnitTests.Maintenance;

public class MaintenancePlanAndWorkOrderTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static MaintenancePlanData PlanData(
        MaintenanceTrigger trigger,
        int? intervalDays,
        decimal? usageInterval,
        int leadDays = 0,
        MaintenanceType type = MaintenanceType.Preventive)
    {
        return new MaintenancePlanData(
            "Lubrication",
            null,
            type,
            trigger,
            intervalDays,
            usageInterval,
            usageInterval is null ? null : "hours",
            leadDays,
            MaintenancePriority.Normal,
            30);
    }

    private static MaintenanceWorkOrder NewWorkOrder(MaintenanceType type = MaintenanceType.Preventive, DateTimeOffset? failureStartedAtUtc = null)
    {
        var workOrderData = new MaintenanceWorkOrderData(
            type,
            MaintenancePriority.High,
            "Spindle check",
            null,
            Today.AddDays(3),
            FailureStartedAtUtc: failureStartedAtUtc);
        return new MaintenanceWorkOrder("MWO-2026-00001", MaintenanceTarget.ForEquipment(Guid.NewGuid()), null, workOrderData, Now, "operator");
    }

    [Fact]
    public void A_target_must_be_either_equipment_or_tool()
    {
        Should.Throw<DomainException>(() => new MaintenanceTarget(null, null).EnsureValid());
        Should.Throw<DomainException>(() => new MaintenanceTarget(Guid.NewGuid(), Guid.NewGuid()).EnsureValid());
        MaintenanceTarget.ForTool(Guid.NewGuid()).EnsureValid();
    }

    [Fact]
    public void Calendar_plan_is_due_lead_days_before_the_due_date_and_overdue_after_it()
    {
        var plan = new MaintenancePlan("PM-01", MaintenanceTarget.ForEquipment(Guid.NewGuid()), null, PlanData(MaintenanceTrigger.Calendar, 30, null, leadDays: 5), Today);

        plan.NextDueOn.ShouldBe(Today.AddDays(30));
        plan.IsDue(Today.AddDays(24)).ShouldBeFalse();
        plan.IsDue(Today.AddDays(25)).ShouldBeTrue();
        plan.IsOverdue(Today.AddDays(30)).ShouldBeFalse();
        plan.IsOverdue(Today.AddDays(31)).ShouldBeTrue();

        plan.RecordPerformed(Today.AddDays(28));
        plan.LastPerformedOn.ShouldBe(Today.AddDays(28));
        plan.NextDueOn.ShouldBe(Today.AddDays(58));
        plan.IsDue(Today.AddDays(31)).ShouldBeFalse();
    }

    [Fact]
    public void Usage_plan_is_due_when_the_meter_reaches_the_interval()
    {
        var plan = new MaintenancePlan("PM-02", MaintenanceTarget.ForEquipment(Guid.NewGuid()), null, PlanData(MaintenanceTrigger.Usage, null, 500), Today);

        plan.NextDueOn.ShouldBeNull();
        plan.RecordMeterReading(499, Now);
        plan.UsageRemaining.ShouldBe(1);
        plan.IsDue(Today).ShouldBeFalse();

        plan.RecordMeterReading(500, Now);
        plan.IsDue(Today).ShouldBeTrue();
        plan.IsOverdue(Today).ShouldBeFalse();

        plan.RecordMeterReading(510, Now);
        plan.IsOverdue(Today).ShouldBeTrue();

        plan.RecordPerformed(Today);
        plan.UsageRemaining.ShouldBe(500);
        plan.IsDue(Today).ShouldBeFalse();
    }

    [Fact]
    public void Meter_readings_cannot_go_down_unless_the_meter_was_reset()
    {
        var plan = new MaintenancePlan("PM-03", MaintenanceTarget.ForEquipment(Guid.NewGuid()), null, PlanData(MaintenanceTrigger.Usage, null, 100), Today);
        plan.RecordMeterReading(80, Now);

        Should.Throw<DomainException>(() => plan.RecordMeterReading(10, Now));

        plan.RecordMeterReading(5, Now, meterWasReset: true);
        plan.CurrentMeterReading.ShouldBe(5);
        plan.UsageSinceLastPerformance.ShouldBe(80);
        plan.UsageRemaining.ShouldBe(20);
    }

    [Fact]
    public void Calendar_or_usage_plan_is_due_by_whichever_comes_first()
    {
        var plan = new MaintenancePlan("PM-04", MaintenanceTarget.ForEquipment(Guid.NewGuid()), null, PlanData(MaintenanceTrigger.CalendarOrUsage, 90, 1000), Today);
        plan.IsDue(Today.AddDays(10)).ShouldBeFalse();

        plan.RecordMeterReading(1000, Now);
        plan.IsDue(Today.AddDays(10)).ShouldBeTrue();
    }

    [Fact]
    public void Inactive_plans_are_never_due()
    {
        var plan = new MaintenancePlan("PM-05", MaintenanceTarget.ForEquipment(Guid.NewGuid()), null, PlanData(MaintenanceTrigger.Calendar, 1, null), Today);
        plan.SetActive(false);

        plan.IsDue(Today.AddDays(10)).ShouldBeFalse();
        plan.IsOverdue(Today.AddDays(10)).ShouldBeFalse();
    }

    [Fact]
    public void Breakdowns_cannot_be_planned()
    {
        Should.Throw<DomainException>(() => new MaintenancePlan(
            "PM-06",
            MaintenanceTarget.ForEquipment(Guid.NewGuid()),
            null,
            PlanData(MaintenanceTrigger.Calendar, 30, null, type: MaintenanceType.Breakdown),
            Today));
    }

    [Fact]
    public void Work_order_runs_through_its_life_cycle_with_segregation_of_duties()
    {
        var workOrder = NewWorkOrder();
        var task = workOrder.AddTask(new MaintenanceTaskData("Measure spindle runout", true, "mm", 0m, 0.02m));
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.Open);

        workOrder.Assign("technician", Now);
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.Assigned);

        Should.Throw<DomainException>(() => workOrder.RecordTask(task.Id, 0.01m, null, Now, "technician"));
        workOrder.Start(Now, "technician");
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.InProgress);

        Should.Throw<DomainException>(() => workOrder.Complete(new MaintenanceCompletionData(null, null, null, null, null), Now, "technician"));

        Should.Throw<DomainException>(() => workOrder.RecordTask(task.Id, 0.05m, null, Now, "technician"));
        var recordedTask = workOrder.RecordTask(task.Id, 0.05m, "Bearing worn, ordered", Now, "technician");
        recordedTask.IsWithinLimits.ShouldBe(false);

        workOrder.AddLabor("technician", 45, Today, null, Now);
        workOrder.LaborMinutes.ShouldBe(45);

        workOrder.Complete(new MaintenanceCompletionData(null, null, "Adjusted", null, null), Now, "technician");
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.Completed);

        Should.Throw<DomainException>(() => workOrder.Close(Now, "technician"));
        workOrder.Close(Now, "supervisor");
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.Closed);
        workOrder.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Hold_resume_and_reopen_follow_the_status_rules()
    {
        var workOrder = NewWorkOrder();
        Should.Throw<DomainException>(() => workOrder.Hold("waiting for parts"));
        workOrder.Start(Now, "technician");
        workOrder.AssignedTechnician.ShouldBe("technician");

        workOrder.Hold("waiting for parts");
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.OnHold);
        workOrder.Resume();
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.InProgress);

        workOrder.Complete(new MaintenanceCompletionData(null, null, null, null, null), Now, "technician");
        workOrder.Reopen("Leak still present");
        workOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.InProgress);
        workOrder.CompletedBy.ShouldBeNull();
    }

    [Fact]
    public void Breakdown_needs_a_cause_and_records_downtime()
    {
        var failedAt = Now.AddHours(-2);
        var workOrder = NewWorkOrder(MaintenanceType.Breakdown, failedAt);
        workOrder.FailureStartedAtUtc.ShouldBe(failedAt);
        workOrder.Start(Now, "technician");

        Should.Throw<DomainException>(() => workOrder.Complete(new MaintenanceCompletionData("HYD", null, null, null, null), Now.AddHours(1), "technician"));
        Should.Throw<DomainException>(() => workOrder.Complete(new MaintenanceCompletionData("HYD", "Hose burst", null, null, failedAt.AddHours(-1)), Now.AddHours(1), "technician"));

        workOrder.Complete(new MaintenanceCompletionData("hyd", "Hose burst", "Hose replaced", null, Now.AddHours(1)), Now.AddHours(1), "technician");
        workOrder.FailureCode.ShouldBe("HYD");
        workOrder.DowntimeMinutes.ShouldBe(180);
    }

    [Fact]
    public void A_failure_cannot_start_after_it_was_reported()
    {
        Should.Throw<DomainException>(() => NewWorkOrder(MaintenanceType.Breakdown, Now.AddMinutes(5)));
    }

    [Fact]
    public void Work_order_with_used_spare_parts_cannot_be_cancelled()
    {
        var workOrder = NewWorkOrder();
        workOrder.Start(Now, "technician");
        var materialId = Guid.NewGuid();
        workOrder.UseSparePart(materialId, 2, null);
        workOrder.UseSparePart(materialId, 1, null);
        workOrder.SpareParts.Single().UsedQuantity.ShouldBe(3);

        Should.Throw<DomainException>(() => workOrder.Cancel("not needed", Now, "supervisor"));

        var otherWorkOrder = NewWorkOrder();
        otherWorkOrder.Cancel("Duplicate", Now, "supervisor");
        otherWorkOrder.Status.ShouldBe(MaintenanceWorkOrderStatus.Cancelled);
        Should.Throw<DomainException>(() => otherWorkOrder.Start(Now, "technician"));
    }

    [Fact]
    public void Labor_is_limited_to_one_day_per_entry_and_needs_started_work()
    {
        var workOrder = NewWorkOrder();
        Should.Throw<DomainException>(() => workOrder.AddLabor("technician", 30, Today, null, Now));
        workOrder.Start(Now, "technician");
        Should.Throw<DomainException>(() => workOrder.AddLabor("technician", 0, Today, null, Now));
        Should.Throw<DomainException>(() => workOrder.AddLabor("technician", 24 * 60 + 1, Today, null, Now));
    }
}
