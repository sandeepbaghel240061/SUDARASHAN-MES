using MES.Domain.Common;
using MES.Domain.Engineering;
using MES.Domain.MasterData;

namespace MES.UnitTests.Domain;

internal static class EngineeringFixtures
{
    public static readonly Guid Pc = Guid.NewGuid(), Kg = Guid.NewGuid(), G = Guid.NewGuid(), M = Guid.NewGuid();
    public static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    public static decimal? Factor(Guid from, Guid to)
    {
        if (from == to) return 1m;
        if (from == G && to == Kg) return 0.001m;
        if (from == Kg && to == G) return 1000m;
        return null;
    }

    /// <summary>A BOM with one released revision "A" holding the given lines.</summary>
    public static (Bom Bom, BomRevision Revision) Released(Guid productId, decimal baseQty, decimal yield, params BomItemData[] lines)
    {
        var bom = new Bom(productId, BomUsage.Manufacturing, null, null, 1, "Test", null, baseQty, Pc, yield);
        var rev = bom.AddRevision("A", "Initial", null, null);
        foreach (var l in lines) rev.AddItem(l);
        rev.Submit("engineer", Now.AddDays(-2));
        bom.ReleaseRevision(rev.Id, "approver", Now.AddDays(-1), null);
        return (bom, rev);
    }
}

public class BomExplosionTests
{
    private static readonly Guid Product = Guid.NewGuid(), SubProduct = Guid.NewGuid();
    private static readonly Guid Steel = Guid.NewGuid(), Bolt = Guid.NewGuid(), SubAssy = Guid.NewGuid(), Paint = Guid.NewGuid();
    private static readonly ExplosionOptions Options = new(EngineeringFixtures.Now);

    [Fact]
    public void Line_quantity_applies_base_quantity_scrap_and_yield()
    {
        var (_, rev) = EngineeringFixtures.Released(Product, 10m, 80m,
            new BomItemData(10, Steel, 5m, EngineeringFixtures.Kg, ScrapPercent: 10m),
            new BomItemData(20, Bolt, 2m, EngineeringFixtures.Pc, IsFixedQuantity: true));

        var steel = rev.Items.Single(i => i.MaterialId == Steel);
        // 5 per 10 → 100 units = 50, +10 % scrap = 55, ÷ 80 % yield = 68.75
        BomExplosion.LineQuantity(steel, 100m, 10m, 80m).ShouldBe(68.75m);
        // Fixed quantity ignores parent quantity and yield, keeps scrap (0 here)
        BomExplosion.LineQuantity(rev.Items.Single(i => i.MaterialId == Bolt), 100m, 10m, 80m).ShouldBe(2m);
    }

    [Fact]
    public void Multi_level_explosion_converts_units_and_skips_phantoms_in_requirements()
    {
        var (subBom, subRev) = EngineeringFixtures.Released(SubProduct, 1m, 100m,
            new BomItemData(10, Steel, 250m, EngineeringFixtures.G),
            new BomItemData(20, Paint, 0.1m, EngineeringFixtures.Kg));
        var (bom, rev) = EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(10, SubAssy, 2m, EngineeringFixtures.Pc, Category: BomItemCategory.Phantom),
            new BomItemData(20, Steel, 1m, EngineeringFixtures.Kg));

        var sub = BomSelector.ToStructure(subBom, subRev);
        var result = BomExplosion.Explode(BomSelector.ToStructure(bom, rev), 3m, Options,
            m => m == SubAssy ? sub : null, EngineeringFixtures.Factor);

        result.Lines.Count.ShouldBe(4);
        result.Lines.Single(l => l.Path == "10").ChildBomId.ShouldBe(subBom.Id);
        result.Lines.Single(l => l.Path == "10/10").RequiredQuantity.ShouldBe(1500m); // 3 × 2 × 250 g
        result.Lines.Single(l => l.Path == "10/20").Level.ShouldBe(2);

        // The phantom itself is not a requirement; steel appears in two units, so twice.
        result.Requirements.ShouldNotContain(r => r.MaterialId == SubAssy);
        result.Requirements.Single(r => r.MaterialId == Steel && r.UomId == EngineeringFixtures.G).Quantity.ShouldBe(1500m);
        result.Requirements.Single(r => r.MaterialId == Steel && r.UomId == EngineeringFixtures.Kg).Quantity.ShouldBe(3m);
        result.Requirements.Single(r => r.MaterialId == Paint).Quantity.ShouldBe(0.6m);
    }

    [Fact]
    public void Recursive_structures_are_detected()
    {
        var a = Guid.NewGuid();
        var (bomA, revA) = EngineeringFixtures.Released(Product, 1m, 100m, new BomItemData(10, SubAssy, 1m, EngineeringFixtures.Pc));
        var (bomB, revB) = EngineeringFixtures.Released(SubProduct, 1m, 100m, new BomItemData(10, a, 1m, EngineeringFixtures.Pc));
        var sA = BomSelector.ToStructure(bomA, revA);
        var sB = BomSelector.ToStructure(bomB, revB);

        var ex = Should.Throw<DomainException>(() => BomExplosion.Explode(sA, 1m, Options, m => m == SubAssy ? sB : m == a ? sA : null, EngineeringFixtures.Factor));
        ex.Message.ShouldContain("Recursive BOM");
    }

    [Fact]
    public void Unconvertible_units_stop_the_branch_with_a_warning()
    {
        var (subBom, subRev) = EngineeringFixtures.Released(SubProduct, 1m, 100m, new BomItemData(10, Steel, 1m, EngineeringFixtures.Kg));
        var (bom, rev) = EngineeringFixtures.Released(Product, 1m, 100m, new BomItemData(10, SubAssy, 2m, EngineeringFixtures.M));
        var sub = BomSelector.ToStructure(subBom, subRev);

        var result = BomExplosion.Explode(BomSelector.ToStructure(bom, rev), 1m, Options, m => m == SubAssy ? sub : null, EngineeringFixtures.Factor);
        result.Lines.Count.ShouldBe(1);
        result.Warnings.Count.ShouldBe(1);
    }

    [Fact]
    public void Alternates_primary_only_or_by_probability()
    {
        var alt = Guid.NewGuid();
        var (bom, rev) = EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(10, Steel, 10m, EngineeringFixtures.Kg, AlternateGroup: "S", AlternatePriority: 1, UsageProbabilityPercent: 70m),
            new BomItemData(20, alt, 10m, EngineeringFixtures.Kg, AlternateGroup: "S", AlternatePriority: 2, UsageProbabilityPercent: 30m));
        var s = BomSelector.ToStructure(bom, rev);

        var primary = BomExplosion.Explode(s, 1m, Options, _ => null, EngineeringFixtures.Factor);
        primary.Requirements.Single().MaterialId.ShouldBe(Steel);
        primary.Requirements.Single().Quantity.ShouldBe(10m);

        var planning = BomExplosion.Explode(s, 1m, Options with { Alternates = AlternateMode.ByProbability }, _ => null, EngineeringFixtures.Factor);
        planning.Requirements.Single(r => r.MaterialId == Steel).Quantity.ShouldBe(7m);
        planning.Requirements.Single(r => r.MaterialId == alt).Quantity.ShouldBe(3m);
    }

    [Fact]
    public void Variant_conditions_and_line_validity_filter_lines()
    {
        var (bom, rev) = EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(10, Steel, 1m, EngineeringFixtures.Kg, VariantCondition: "color=red"),
            new BomItemData(20, Paint, 1m, EngineeringFixtures.Kg, VariantCondition: "color=blue; size=L"),
            new BomItemData(30, Bolt, 4m, EngineeringFixtures.Pc, ValidFrom: EngineeringFixtures.Now.AddDays(10)));
        var s = BomSelector.ToStructure(bom, rev);

        var red = BomExplosion.Explode(s, 1m, Options with { VariantAttributes = "Color=Red, size=M" }, _ => null, EngineeringFixtures.Factor);
        red.Requirements.Select(r => r.MaterialId).ShouldBe([Steel]);

        var later = BomExplosion.Explode(s, 1m, new ExplosionOptions(EngineeringFixtures.Now.AddDays(11), "color=blue;size=L"), _ => null, EngineeringFixtures.Factor);
        later.Requirements.Select(r => r.MaterialId).OrderBy(x => x).ShouldBe(new[] { Paint, Bolt }.OrderBy(x => x));

        VariantConditions.Matches(null, "anything").ShouldBeTrue();
        VariantConditions.Matches("color=red", null).ShouldBeFalse();
        Should.Throw<DomainException>(() => VariantConditions.Parse("color"));
    }
}

public class BomRulesTests
{
    private static readonly Guid Product = Guid.NewGuid(), Self = Guid.NewGuid(), A = Guid.NewGuid(), B = Guid.NewGuid();

    [Fact]
    public void Validator_reports_errors_and_warnings()
    {
        var bom = new Bom(Product, BomUsage.Engineering, null, null, 1, "E", null, 1m, EngineeringFixtures.Pc, 100m);
        var rev = bom.AddRevision("A", "x", null, null);
        rev.AddItem(new BomItemData(10, Self, 1m, EngineeringFixtures.Pc));
        rev.AddItem(new BomItemData(20, A, 1m, EngineeringFixtures.M, OperationNumber: 99));
        rev.AddItem(new BomItemData(30, B, 1m, EngineeringFixtures.Pc, AlternateGroup: "X", AlternatePriority: 2));

        var materials = new Dictionary<Guid, MaterialFacts>
        {
            [Self] = new(Self, "SELF", MaterialStatus.Active, EngineeringFixtures.Pc),
            [A] = new(A, "A", MaterialStatus.Obsolete, EngineeringFixtures.Kg),
            [B] = new(B, "B", MaterialStatus.Draft, EngineeringFixtures.Pc),
        };
        var issues = BomValidator.Validate(rev, new BomValidationContext(materials, Self, new HashSet<int> { 10 }, EngineeringFixtures.Factor));

        issues.ShouldContain(i => i.Severity == IssueSeverity.Error && i.ItemNumber == 10 && i.Message.Contains("cannot contain itself"));
        issues.ShouldContain(i => i.Severity == IssueSeverity.Error && i.Message.Contains("obsolete"));
        issues.ShouldContain(i => i.Severity == IssueSeverity.Error && i.Message.Contains("cannot be converted"));
        issues.ShouldContain(i => i.Severity == IssueSeverity.Warning && i.Message.Contains("Operation 99"));
        issues.ShouldContain(i => i.Severity == IssueSeverity.Warning && i.Message.Contains("Draft"));
        issues.ShouldContain(i => i.Severity == IssueSeverity.Error && i.Message.Contains("exactly one line with priority 1"));
    }

    [Fact]
    public void Item_rules_and_reordering()
    {
        var bom = new Bom(Product, BomUsage.Engineering, null, null, 1, "E", null, 1m, EngineeringFixtures.Pc, 100m);
        var rev = bom.AddRevision("A", "x", null, null);
        var first = rev.AddItem(new BomItemData(null, A, 1m, EngineeringFixtures.Pc));
        var second = rev.AddItem(new BomItemData(null, B, 2m, EngineeringFixtures.Pc));
        first.ItemNumber.ShouldBe(10);
        second.ItemNumber.ShouldBe(20);

        Should.Throw<DomainException>(() => rev.AddItem(new BomItemData(20, A, 1m, EngineeringFixtures.Pc)));
        Should.Throw<DomainException>(() => rev.AddItem(new BomItemData(null, A, 0m, EngineeringFixtures.Pc)));
        Should.Throw<DomainException>(() => rev.AddItem(new BomItemData(null, A, 1m, EngineeringFixtures.Pc, ScrapPercent: 100m)));
        Should.Throw<DomainException>(() => first.AddSubstitute(A, 1m, 1, null, null, null));

        rev.BeginRenumbering();
        rev.Reorder([second.Id, first.Id]);
        second.ItemNumber.ShouldBe(10);
        first.ItemNumber.ShouldBe(20);
    }

    [Fact]
    public void Release_requires_review_by_someone_else_and_supersedes_the_previous_revision()
    {
        var (bom, revA) = EngineeringFixtures.Released(Product, 1m, 100m, new BomItemData(10, A, 1m, EngineeringFixtures.Pc));
        Should.Throw<DomainException>(() => revA.Edit("changed", null)); // released revisions are frozen

        var revB = bom.AddRevision("B", "More A", null, revA.Id);
        revB.Items.Count.ShouldBe(1);
        revB.UpdateItem(revB.Items.Single().Id, revB.Items.Single().ToData() with { Quantity = 2m });
        revB.Submit("engineer", EngineeringFixtures.Now);
        Should.Throw<DomainException>(() => bom.ReleaseRevision(revB.Id, "ENGINEER", EngineeringFixtures.Now, null));

        var effective = EngineeringFixtures.Now.AddDays(7);
        bom.ReleaseRevision(revB.Id, "quality", EngineeringFixtures.Now, "ok", effectiveFrom: effective);
        revA.Status.ShouldBe(RevisionStatus.Superseded);
        revA.EffectiveTo.ShouldBe(effective);
        bom.EffectiveRevision(EngineeringFixtures.Now)!.RevisionCode.ShouldBe("A");
        bom.EffectiveRevision(effective)!.RevisionCode.ShouldBe("B");

        var diff = BomComparer.Compare(revA.Items, revB.Items);
        diff.Single().Kind.ShouldBe(ChangeKind.Changed);
        diff.Single().Changes.Single().Field.ShouldBe("Quantity");

        RevisionRules.NextCode(["A", "B"]).ShouldBe("C");
        Should.Throw<DomainException>(() => bom.AddRevision("b", null, null, null));
    }

    [Fact]
    public void Selector_prefers_requested_usage_plant_and_lowest_alternative()
    {
        var plant = Guid.NewGuid();
        Bom Make(BomUsage usage, Guid? p, int alt)
        {
            var b = new Bom(Product, usage, p, null, alt, $"{usage}{alt}", null, 1m, EngineeringFixtures.Pc, 100m);
            var r = b.AddRevision("A", "x", null, null);
            r.AddItem(new BomItemData(10, A, 1m, EngineeringFixtures.Pc));
            r.Submit("e", EngineeringFixtures.Now.AddDays(-1));
            b.ReleaseRevision(r.Id, "q", EngineeringFixtures.Now.AddDays(-1), null);
            return b;
        }
        var eng = Make(BomUsage.Engineering, null, 1);
        var mfg2 = Make(BomUsage.Manufacturing, null, 2);
        var mfgPlant = Make(BomUsage.Manufacturing, plant, 3);

        BomSelector.Select([eng, mfg2, mfgPlant], BomUsage.Manufacturing, plant, null, EngineeringFixtures.Now)!.Value.Bom.ShouldBe(mfgPlant);
        BomSelector.Select([eng, mfg2, mfgPlant], BomUsage.Manufacturing, null, null, EngineeringFixtures.Now)!.Value.Bom.ShouldBe(mfg2);
        BomSelector.Select([eng], BomUsage.Manufacturing, null, null, EngineeringFixtures.Now)!.Value.Bom.ShouldBe(eng);
    }
}

public class RoutingTests
{
    private static readonly Guid Product = Guid.NewGuid();

    private static (Routing, RoutingRevision) Build(RoutingType type = RoutingType.Standard, RoutingScope? scope = null, int alt = 1, string code = "R1")
    {
        var r = new Routing(code, Product, type, alt, "Routing", null, scope ?? new RoutingScope());
        var rev = r.AddRevision("A", "Initial", null, null);
        rev.AddOperation(new RoutingOperationData(10, "Cut", OperationType.Machining, SetupTimeSeconds: 600, CycleTimeSeconds: 30));
        rev.AddOperation(new RoutingOperationData(20, "Weld", OperationType.Assembly, CycleTimeSeconds: 120, BaseQuantity: 2));
        rev.AddOperation(new RoutingOperationData(30, "Paint", OperationType.Processing, CycleTimeSeconds: 20));
        rev.AddOperation(new RoutingOperationData(40, "Pack", OperationType.Packaging, CycleTimeSeconds: 10, LaborCount: 2));
        return (r, rev);
    }

    [Fact]
    public void Sequential_schedule_without_links()
    {
        var (_, rev) = Build();
        var s = RoutingNetwork.Schedule(rev, 10m);
        // 600 + 300, 600 (120 per 2 units), 200, 100
        s.LeadTimeSeconds.ShouldBe(1800m);
        s.TotalWorkSeconds.ShouldBe(1800m);
        s.LaborSeconds.ShouldBe(1900m);
        s.Operations.ShouldAllBe(o => o.IsCritical);
        s.BottleneckOperation.ShouldBe(20);
        s.BottleneckCycleSecondsPerUnit.ShouldBe(60m);
    }

    [Fact]
    public void Parallel_branches_overlap_and_critical_path_is_marked()
    {
        var (_, rev) = Build();
        rev.AddLink(10, 20);
        rev.AddLink(10, 30);
        rev.AddLink(20, 40);
        rev.AddLink(30, 40);
        var s = RoutingNetwork.Schedule(rev, 10m);
        s.LeadTimeSeconds.ShouldBe(900m + 600m + 100m);
        s.Operations.Single(o => o.OperationNumber == 30).IsCritical.ShouldBeFalse();
        s.Operations.Single(o => o.OperationNumber == 20).StartSeconds.ShouldBe(900m);
        s.Operations.Single(o => o.OperationNumber == 40).Predecessors.ShouldBe([20, 30]);

        Should.Throw<DomainException>(() => rev.AddLink(40, 10)); // loop
        Should.Throw<DomainException>(() => rev.AddLink(10, 10));
    }

    [Fact]
    public void Removing_an_operation_drops_its_links()
    {
        var (_, rev) = Build();
        rev.AddLink(10, 30);
        rev.RemoveOperation(rev.Operations.Single(o => o.OperationNumber == 30).Id);
        rev.Links.ShouldBeEmpty();
    }

    [Fact]
    public void Quality_checkpoint_limits()
    {
        var (_, rev) = Build();
        var op = rev.Operations.First();
        var cp = op.AddCheckpoint(new QualityCheckpointData(null, "Diameter", CheckpointType.Variable, 10m, 9.9m, 10.1m));
        cp.IsWithinLimits(10.05m).ShouldBeTrue();
        cp.IsWithinLimits(10.2m).ShouldBeFalse();
        Should.Throw<DomainException>(() => op.AddCheckpoint(new QualityCheckpointData(null, "Bad", CheckpointType.Variable, 10m, 11m, 9m)));
    }

    [Fact]
    public void Selection_prefers_most_specific_scope_and_excludes_rework()
    {
        var plant = Guid.NewGuid();
        Routing Release(Routing r, RoutingRevision rev)
        {
            rev.Submit("e", EngineeringFixtures.Now.AddDays(-1));
            r.ReleaseRevision(rev.Id, "q", EngineeringFixtures.Now.AddDays(-1), null);
            return r;
        }
        var (g, grev) = Build(code: "G");
        var global = Release(g, grev);
        var (p, prev) = Build(scope: new RoutingScope(PlantId: plant), code: "P");
        Release(p, prev);
        var (rw, rwrev) = Build(RoutingType.Rework, code: "RW");
        Release(rw, rwrev);
        var (small, srev) = Build(scope: new RoutingScope(PlantId: plant, MaxLotSize: 5), alt: 1, code: "S");
        Release(small, srev);

        var at = EngineeringFixtures.Now;
        RoutingSelector.Select([global, p, rw, small], new RoutingSelectionCriteria(Product, at, plant, Quantity: 100))!.Value.Routing.Code.ShouldBe("P");
        RoutingSelector.Select([global, p, rw, small], new RoutingSelectionCriteria(Product, at, null))!.Value.Routing.Code.ShouldBe("G");
        RoutingSelector.Select([global, p, rw, small], new RoutingSelectionCriteria(Product, at, Type: RoutingType.Rework))!.Value.Routing.Code.ShouldBe("RW");
        RoutingSelector.Select([p], new RoutingSelectionCriteria(Product, at.AddDays(-5), plant)).ShouldBeNull();
    }
}

public class ChangeOrderTests
{
    private static readonly Guid Product = Guid.NewGuid(), Mat = Guid.NewGuid();

    private static (ChangeOrder Co, Bom Bom, BomRevision RevA, BomRevision RevB) Setup()
    {
        var (bom, revA) = EngineeringFixtures.Released(Product, 1m, 100m, new BomItemData(10, Mat, 1m, EngineeringFixtures.Pc));
        var revB = bom.AddRevision("B", "Increase quantity", null, revA.Id);
        var co = new ChangeOrder("ECO-2026-0001", "Increase quantity", "Customer asked for two", ChangeReason.CustomerRequest, ChangePriority.High, "alice");
        co.AddApprovalStep("Engineering review");
        co.AddApprovalStep("Quality review");
        ChangeOrderCoordinator.AddBomRevision(co, bom, revB, null);
        return (co, bom, revA, revB);
    }

    [Fact]
    public void Full_workflow_releases_revisions_and_issues_a_notice()
    {
        var (co, bom, revA, revB) = Setup();
        Should.Throw<DomainException>(() => revB.Submit("alice", EngineeringFixtures.Now)); // controlled by the ECO

        ChangeOrderCoordinator.Submit(co, [revB], "alice", EngineeringFixtures.Now);
        revB.Status.ShouldBe(RevisionStatus.InReview);
        Should.Throw<DomainException>(() => bom.ReleaseRevision(revB.Id, "bob", EngineeringFixtures.Now, null));

        Should.Throw<DomainException>(() => co.Approve("alice", EngineeringFixtures.Now, null)); // requester
        co.Approve("bob", EngineeringFixtures.Now, null).ShouldBeFalse();
        co.CurrentStep!.StepName.ShouldBe("Quality review");
        Should.Throw<DomainException>(() => co.Approve("bob", EngineeringFixtures.Now, null)); // second step, same person
        co.Approve("carol", EngineeringFixtures.Now, "ok").ShouldBeTrue();
        co.Status.ShouldBe(ChangeOrderStatus.Approved);

        ChangeOrderCoordinator.Implement(co, [(bom, revB)], [], "bob", EngineeringFixtures.Now, "ECN-2026-0001", null);
        co.Status.ShouldBe(ChangeOrderStatus.Implemented);
        co.NoticeNumber.ShouldBe("ECN-2026-0001");
        revB.Status.ShouldBe(RevisionStatus.Released);
        revA.Status.ShouldBe(RevisionStatus.Superseded);
        bom.EffectiveRevision(EngineeringFixtures.Now)!.Id.ShouldBe(revB.Id);
    }

    [Fact]
    public void Planned_future_date_becomes_the_effective_date()
    {
        var (co, bom, revA, revB) = Setup();
        var planned = EngineeringFixtures.Now.AddDays(30);
        co.Update(co.Title, co.Description, co.Reason, co.Priority, planned, null, StockDisposition.UseUp);
        ChangeOrderCoordinator.Submit(co, [revB], "alice", EngineeringFixtures.Now);
        co.Approve("bob", EngineeringFixtures.Now, null);
        co.Approve("carol", EngineeringFixtures.Now, null);
        ChangeOrderCoordinator.Implement(co, [(bom, revB)], [], "carol", EngineeringFixtures.Now, "ECN-2026-0002", "Use up stock");

        bom.EffectiveRevision(EngineeringFixtures.Now.AddDays(1))!.Id.ShouldBe(revA.Id);
        bom.EffectiveRevision(planned)!.Id.ShouldBe(revB.Id);
    }

    [Fact]
    public void Return_reject_and_cancel_hand_revisions_back()
    {
        var (co, _, _, revB) = Setup();
        ChangeOrderCoordinator.Submit(co, [revB], "alice", EngineeringFixtures.Now);
        ChangeOrderCoordinator.ReturnForRework(co, [revB], "bob", EngineeringFixtures.Now, "Add drawing");
        co.Status.ShouldBe(ChangeOrderStatus.Draft);
        revB.Status.ShouldBe(RevisionStatus.Draft);
        revB.ChangeOrderId.ShouldBe(co.Id); // still part of the ECO for rework

        ChangeOrderCoordinator.Submit(co, [revB], "alice", EngineeringFixtures.Now);
        ChangeOrderCoordinator.Reject(co, [revB], "bob", EngineeringFixtures.Now, "Not needed");
        co.Status.ShouldBe(ChangeOrderStatus.Rejected);
        revB.Status.ShouldBe(RevisionStatus.Draft);
        revB.ChangeOrderId.ShouldBeNull();
        Should.Throw<DomainException>(() => co.Cancel("alice", EngineeringFixtures.Now, "x"));
    }

    [Fact]
    public void Submission_needs_items_steps_and_description()
    {
        var co = new ChangeOrder("ECO-2026-0003", "Empty", null, ChangeReason.DesignChange, ChangePriority.Low, "alice");
        Should.Throw<DomainException>(() => co.Submit("alice", EngineeringFixtures.Now));
    }
}

public class EquipmentAndResourceTests
{
    [Fact]
    public void Equipment_cannot_be_its_own_ancestor()
    {
        var plant = Guid.NewGuid();
        var line = new Equipment("LINE-1", "Line", EquipmentClass.Conveyor, plant);
        var robot = new Equipment("ROB-1", "Robot", EquipmentClass.Robot, plant);
        robot.SetParent(line.Id, [line.Id]);
        Should.Throw<DomainException>(() => line.SetParent(robot.Id, [robot.Id, line.Id]));
        Should.Throw<DomainException>(() => line.SetParent(line.Id, [line.Id]));

        robot.SetProperty("Payload", "20", "kg");
        robot.SetProperty("payload", "25", "kg");
        robot.Properties.Single().Value.ShouldBe("25");
    }

    [Fact]
    public void Resource_capacity_and_rules()
    {
        var r = new ManufacturingResource("CNC-GRP", "CNC group", ResourceType.Machine, Guid.NewGuid());
        r.Update("CNC group", null, ResourceType.Machine, null, null, 3, 16m, 85m, 45m, "eur");
        r.CapacityHoursPerDay.ShouldBe(40.8m);
        r.CurrencyCode.ShouldBe("EUR");
        Should.Throw<DomainException>(() => r.Update("x", null, ResourceType.Machine, null, null, 1, 25m, 100m, null, null));
        Should.Throw<DomainException>(() => r.Update("x", null, ResourceType.Machine, null, null, 1, 8m, 100m, 10m, null));
    }
}
