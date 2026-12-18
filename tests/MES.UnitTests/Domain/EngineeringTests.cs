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
        if (from == to)
        {
            return 1m;
        }
        if (from == G && to == Kg)
        {
            return 0.001m;
        }
        if (from == Kg && to == G)
        {
            return 1000m;
        }
        return null;
    }

    /// <summary>A BOM with one released revision "A" holding the given lines.</summary>
    public static (Bom Bom, BomRevision Revision) Released(
        Guid productId,
        decimal baseQty,
        decimal yield,
        params BomItemData[] lines)
    {
        var bom = new Bom(productId, BomUsage.Manufacturing, null, null, 1, "Test", null, baseQty, Pc, yield);
        var revision = bom.AddRevision("A", "Initial", null, null);
        foreach (var bomItemData in lines)
        {
            revision.AddItem(bomItemData);
        }
        revision.Submit("engineer", Now.AddDays(-2));
        bom.ReleaseRevision(revision.Id, "approver", Now.AddDays(-1), null);
        return (bom, revision);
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
        var (_, revision) = EngineeringFixtures.Released(Product, 10m, 80m,
            new BomItemData(10, Steel, 5m, EngineeringFixtures.Kg, ScrapPercent: 10m),
            new BomItemData(20, Bolt, 2m, EngineeringFixtures.Pc, IsFixedQuantity: true));

        var steel = revision.Items.Single(bomItem => bomItem.MaterialId == Steel);
        // 5 per 10 → 100 units = 50, +10 % scrap = 55, ÷ 80 % yield = 68.75
        BomExplosion.LineQuantity(steel, 100m, 10m, 80m).ShouldBe(68.75m);
        // Fixed quantity ignores parent quantity and yield, keeps scrap (0 here)
        BomExplosion
            .LineQuantity(revision.Items.Single(bomItem => bomItem.MaterialId == Bolt), 100m, 10m, 80m)
            .ShouldBe(2m);
    }

    [Fact]
    public void Multi_level_explosion_converts_units_and_skips_phantoms_in_requirements()
    {
        var (subBom, subRevision) = EngineeringFixtures.Released(SubProduct, 1m, 100m,
            new BomItemData(10, Steel, 250m, EngineeringFixtures.G),
            new BomItemData(20, Paint, 0.1m, EngineeringFixtures.Kg));
        var (bom, revision) = EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(10, SubAssy, 2m, EngineeringFixtures.Pc, Category: BomItemCategory.Phantom),
            new BomItemData(20, Steel, 1m, EngineeringFixtures.Kg));

        var subStructure = BomSelector.ToStructure(subBom, subRevision);
        var result = BomExplosion.Explode(BomSelector.ToStructure(bom, revision), 3m, Options,
            materialId => materialId == SubAssy ? subStructure : null, EngineeringFixtures.Factor);

        result.Lines.Count.ShouldBe(4);
        result.Lines.Single(explodedLine => explodedLine.Path == "10").ChildBomId.ShouldBe(subBom.Id);
        result.Lines
            .Single(explodedLine => explodedLine.Path == "10/10").RequiredQuantity
            .ShouldBe(1500m); // 3 × 2 × 250 g
        result.Lines.Single(explodedLine => explodedLine.Path == "10/20").Level.ShouldBe(2);

        // The phantom itself is not a requirement; steel appears in two units, so twice.
        result.Requirements.ShouldNotContain(materialRequirement => materialRequirement.MaterialId == SubAssy);
        result.Requirements
            .Single(materialRequirement => materialRequirement.MaterialId == Steel
                && materialRequirement.UomId == EngineeringFixtures.G).Quantity
            .ShouldBe(1500m);
        result.Requirements
            .Single(materialRequirement => materialRequirement.MaterialId == Steel
                && materialRequirement.UomId == EngineeringFixtures.Kg).Quantity
            .ShouldBe(3m);
        result.Requirements
            .Single(materialRequirement => materialRequirement.MaterialId == Paint).Quantity
            .ShouldBe(0.6m);
    }

    [Fact]
    public void Recursive_structures_are_detected()
    {
        var otherMaterialId = Guid.NewGuid();
        var (firstBom, revisionA) = EngineeringFixtures.Released(
            Product,
            1m,
            100m,
            new BomItemData(10, SubAssy, 1m, EngineeringFixtures.Pc));
        var (secondBom, revisionB) = EngineeringFixtures.Released(
            SubProduct,
            1m,
            100m,
            new BomItemData(10, otherMaterialId, 1m, EngineeringFixtures.Pc));
        var firstSchedule = BomSelector.ToStructure(firstBom, revisionA);
        var secondSchedule = BomSelector.ToStructure(secondBom, revisionB);

        var exception = Should.Throw<DomainException>(() => BomExplosion.Explode(
            firstSchedule,
            1m,
            Options,
            materialId => materialId == SubAssy ? secondSchedule
            : materialId == otherMaterialId ? firstSchedule
            : null,
            EngineeringFixtures.Factor));
        exception.Message.ShouldContain("Recursive BOM");
    }

    [Fact]
    public void Unconvertible_units_stop_the_branch_with_a_warning()
    {
        var (subBom, subRevision) = EngineeringFixtures.Released(
            SubProduct,
            1m,
            100m,
            new BomItemData(10, Steel, 1m, EngineeringFixtures.Kg));
        var (bom, revision) = EngineeringFixtures.Released(
            Product,
            1m,
            100m,
            new BomItemData(10, SubAssy, 2m, EngineeringFixtures.M));
        var subStructure = BomSelector.ToStructure(subBom, subRevision);

        var result = BomExplosion.Explode(
            BomSelector.ToStructure(bom, revision),
            1m,
            Options,
            materialId => materialId == SubAssy ? subStructure : null,
            EngineeringFixtures.Factor);
        result.Lines.Count.ShouldBe(1);
        result.Warnings.Count.ShouldBe(1);
    }

    [Fact]
    public void Alternates_primary_only_or_by_probability()
    {
        var alternativeId = Guid.NewGuid();
        var (bom, revision) = EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(
                10,
                Steel,
                10m,
                EngineeringFixtures.Kg,
                AlternateGroup: "S",
                AlternatePriority: 1,
                UsageProbabilityPercent: 70m),
            new BomItemData(
                20,
                alternativeId,
                10m,
                EngineeringFixtures.Kg,
                AlternateGroup: "S",
                AlternatePriority: 2,
                UsageProbabilityPercent: 30m));
        var bomStructure = BomSelector.ToStructure(bom, revision);

        var primary = BomExplosion.Explode(bomStructure, 1m, Options, _ => null, EngineeringFixtures.Factor);
        primary.Requirements.Single().MaterialId.ShouldBe(Steel);
        primary.Requirements.Single().Quantity.ShouldBe(10m);

        var planning = BomExplosion.Explode(
            bomStructure,
            1m,
            Options with { Alternates = AlternateMode.ByProbability },
            _ => null,
            EngineeringFixtures.Factor);
        planning.Requirements
            .Single(materialRequirement => materialRequirement.MaterialId == Steel).Quantity
            .ShouldBe(7m);
        planning.Requirements
            .Single(materialRequirement => materialRequirement.MaterialId == alternativeId).Quantity
            .ShouldBe(3m);
    }

    [Fact]
    public void Variant_conditions_and_line_validity_filter_lines()
    {
        var (bom, revision) = EngineeringFixtures.Released(Product, 1m, 100m,
            new BomItemData(10, Steel, 1m, EngineeringFixtures.Kg, VariantCondition: "color=red"),
            new BomItemData(20, Paint, 1m, EngineeringFixtures.Kg, VariantCondition: "color=blue; size=L"),
            new BomItemData(30, Bolt, 4m, EngineeringFixtures.Pc, ValidFrom: EngineeringFixtures.Now.AddDays(10)));
        var bomStructure = BomSelector.ToStructure(bom, revision);

        var red = BomExplosion.Explode(
            bomStructure,
            1m,
            Options with { VariantAttributes = "Color=Red, size=M" },
            _ => null,
            EngineeringFixtures.Factor);
        red.Requirements.Select(materialRequirement => materialRequirement.MaterialId).ShouldBe([Steel]);

        var later = BomExplosion.Explode(
            bomStructure,
            1m,
            new ExplosionOptions(EngineeringFixtures.Now.AddDays(11), "color=blue;size=L"),
            _ => null,
            EngineeringFixtures.Factor);
        later.Requirements
            .Select(materialRequirement => materialRequirement.MaterialId)
            .OrderBy(materialId => materialId)
            .ShouldBe(new[] { Paint, Bolt }.OrderBy(materialId => materialId));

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
        var revision = bom.AddRevision("A", "x", null, null);
        revision.AddItem(new BomItemData(10, Self, 1m, EngineeringFixtures.Pc));
        revision.AddItem(new BomItemData(20, A, 1m, EngineeringFixtures.M, OperationNumber: 99));
        revision.AddItem(new BomItemData(30, B, 1m, EngineeringFixtures.Pc, AlternateGroup: "X", AlternatePriority: 2));

        var materials = new Dictionary<Guid, MaterialFacts>
        {
            [Self] = new(Self, "SELF", MaterialStatus.Active, EngineeringFixtures.Pc),
            [A] = new(A, "A", MaterialStatus.Obsolete, EngineeringFixtures.Kg),
            [B] = new(B, "B", MaterialStatus.Draft, EngineeringFixtures.Pc),
        };
        var issues = BomValidator.Validate(
            revision,
            new BomValidationContext(materials, Self, new HashSet<int> { 10 }, EngineeringFixtures.Factor));

        issues.ShouldContain(validationIssue => validationIssue.Severity == IssueSeverity.Error
            && validationIssue.ItemNumber == 10
            && validationIssue.Message.Contains("cannot contain itself"));
        issues.ShouldContain(validationIssue => validationIssue.Severity == IssueSeverity.Error
            && validationIssue.Message.Contains("obsolete"));
        issues.ShouldContain(validationIssue => validationIssue.Severity == IssueSeverity.Error
            && validationIssue.Message.Contains("cannot be converted"));
        issues.ShouldContain(validationIssue => validationIssue.Severity == IssueSeverity.Warning
            && validationIssue.Message.Contains("Operation 99"));
        issues.ShouldContain(validationIssue => validationIssue.Severity == IssueSeverity.Warning
            && validationIssue.Message.Contains("Draft"));
        issues.ShouldContain(validationIssue => validationIssue.Severity == IssueSeverity.Error
            && validationIssue.Message.Contains("exactly one line with priority 1"));
    }

    [Fact]
    public void Item_rules_and_reordering()
    {
        var bom = new Bom(Product, BomUsage.Engineering, null, null, 1, "E", null, 1m, EngineeringFixtures.Pc, 100m);
        var revision = bom.AddRevision("A", "x", null, null);
        var first = revision.AddItem(new BomItemData(null, A, 1m, EngineeringFixtures.Pc));
        var second = revision.AddItem(new BomItemData(null, B, 2m, EngineeringFixtures.Pc));
        first.ItemNumber.ShouldBe(10);
        second.ItemNumber.ShouldBe(20);

        Should.Throw<DomainException>(() => revision.AddItem(new BomItemData(20, A, 1m, EngineeringFixtures.Pc)));
        Should.Throw<DomainException>(() => revision.AddItem(new BomItemData(null, A, 0m, EngineeringFixtures.Pc)));
        Should.Throw<DomainException>(() => revision.AddItem(new BomItemData(
            null,
            A,
            1m,
            EngineeringFixtures.Pc,
            ScrapPercent: 100m)));
        Should.Throw<DomainException>(() => first.AddSubstitute(A, 1m, 1, null, null, null));

        revision.BeginRenumbering();
        revision.Reorder([second.Id, first.Id]);
        second.ItemNumber.ShouldBe(10);
        first.ItemNumber.ShouldBe(20);
    }

    [Fact]
    public void Release_requires_review_by_someone_else_and_supersedes_the_previous_revision()
    {
        var (bom, revisionA) = EngineeringFixtures.Released(
            Product,
            1m,
            100m,
            new BomItemData(10, A, 1m, EngineeringFixtures.Pc));
        Should.Throw<DomainException>(() => revisionA.Edit("changed", null)); // released revisions are frozen

        var revisionB = bom.AddRevision("B", "More A", null, revisionA.Id);
        revisionB.Items.Count.ShouldBe(1);
        revisionB.UpdateItem(revisionB.Items.Single().Id, revisionB.Items.Single().ToData() with { Quantity = 2m });
        revisionB.Submit("engineer", EngineeringFixtures.Now);
        Should.Throw<DomainException>(() => bom.ReleaseRevision(
            revisionB.Id,
            "ENGINEER",
            EngineeringFixtures.Now,
            null));

        var effective = EngineeringFixtures.Now.AddDays(7);
        bom.ReleaseRevision(revisionB.Id, "quality", EngineeringFixtures.Now, "ok", effectiveFrom: effective);
        revisionA.Status.ShouldBe(RevisionStatus.Superseded);
        revisionA.EffectiveTo.ShouldBe(effective);
        bom.EffectiveRevision(EngineeringFixtures.Now)!.RevisionCode.ShouldBe("A");
        bom.EffectiveRevision(effective)!.RevisionCode.ShouldBe("B");

        var diff = BomComparer.Compare(revisionA.Items, revisionB.Items);
        diff.Single().Kind.ShouldBe(ChangeKind.Changed);
        diff.Single().Changes.Single().Field.ShouldBe("Quantity");

        RevisionRules.NextCode(["A", "B"]).ShouldBe("C");
        Should.Throw<DomainException>(() => bom.AddRevision("b", null, null, null));
    }

    [Fact]
    public void Selector_prefers_requested_usage_plant_and_lowest_alternative()
    {
        var plant = Guid.NewGuid();
        Bom Make(BomUsage usage, Guid? plantId, int alternative)
        {
            var bom = new Bom(
                Product,
                usage,
                plantId,
                null,
                alternative,
                $"{usage}{alternative}",
                null,
                1m,
                EngineeringFixtures.Pc,
                100m);
            var bomRevision = bom.AddRevision("A", "x", null, null);
            bomRevision.AddItem(new BomItemData(10, A, 1m, EngineeringFixtures.Pc));
            bomRevision.Submit("e", EngineeringFixtures.Now.AddDays(-1));
            bom.ReleaseRevision(bomRevision.Id, "q", EngineeringFixtures.Now.AddDays(-1), null);
            return bom;
        }
        var engineer = Make(BomUsage.Engineering, null, 1);
        var secondManufacturingPlant = Make(BomUsage.Manufacturing, null, 2);
        var manufacturingPlant = Make(BomUsage.Manufacturing, plant, 3);

        BomSelector.Select(
            [engineer, secondManufacturingPlant, manufacturingPlant],
            BomUsage.Manufacturing,
            plant,
            null,
            EngineeringFixtures.Now)!.Value.Bom.ShouldBe(manufacturingPlant);
        BomSelector.Select(
            [engineer, secondManufacturingPlant, manufacturingPlant],
            BomUsage.Manufacturing,
            null,
            null,
            EngineeringFixtures.Now)!.Value.Bom.ShouldBe(secondManufacturingPlant);
        BomSelector.Select(
            [engineer],
            BomUsage.Manufacturing,
            null,
            null,
            EngineeringFixtures.Now)!.Value.Bom.ShouldBe(engineer);
    }
}

public class RoutingTests
{
    private static readonly Guid Product = Guid.NewGuid();

    private static (Routing, RoutingRevision) Build(
        RoutingType type = RoutingType.Standard,
        RoutingScope? scope = null,
        int alternative = 1,
        string code = "R1")
    {
        var routing = new Routing(code, Product, type, alternative, "Routing", null, scope ?? new RoutingScope());
        var revision = routing.AddRevision("A", "Initial", null, null);
        revision.AddOperation(new RoutingOperationData(
            10,
            "Cut",
            OperationType.Machining,
            SetupTimeSeconds: 600,
            CycleTimeSeconds: 30));
        revision.AddOperation(new RoutingOperationData(
            20,
            "Weld",
            OperationType.Assembly,
            CycleTimeSeconds: 120,
            BaseQuantity: 2));
        revision.AddOperation(new RoutingOperationData(30, "Paint", OperationType.Processing, CycleTimeSeconds: 20));
        revision.AddOperation(new RoutingOperationData(
            40,
            "Pack",
            OperationType.Packaging,
            CycleTimeSeconds: 10,
            LaborCount: 2));
        return (routing, revision);
    }

    [Fact]
    public void Sequential_schedule_without_links()
    {
        var (_, revision) = Build();
        var routingSchedule = RoutingNetwork.Schedule(revision, 10m);
        // 600 + 300, 600 (120 per 2 units), 200, 100
        routingSchedule.LeadTimeSeconds.ShouldBe(1800m);
        routingSchedule.TotalWorkSeconds.ShouldBe(1800m);
        routingSchedule.LaborSeconds.ShouldBe(1900m);
        routingSchedule.Operations.ShouldAllBe(scheduledOperation => scheduledOperation.IsCritical);
        routingSchedule.BottleneckOperation.ShouldBe(20);
        routingSchedule.BottleneckCycleSecondsPerUnit.ShouldBe(60m);
    }

    [Fact]
    public void Parallel_branches_overlap_and_critical_path_is_marked()
    {
        var (_, revision) = Build();
        revision.AddLink(10, 20);
        revision.AddLink(10, 30);
        revision.AddLink(20, 40);
        revision.AddLink(30, 40);
        var routingSchedule = RoutingNetwork.Schedule(revision, 10m);
        routingSchedule.LeadTimeSeconds.ShouldBe(900m + 600m + 100m);
        routingSchedule.Operations
            .Single(scheduledOperation => scheduledOperation.OperationNumber == 30).IsCritical
            .ShouldBeFalse();
        routingSchedule.Operations
            .Single(scheduledOperation => scheduledOperation.OperationNumber == 20).StartSeconds
            .ShouldBe(900m);
        routingSchedule.Operations
            .Single(scheduledOperation => scheduledOperation.OperationNumber == 40).Predecessors
            .ShouldBe([20, 30]);

        Should.Throw<DomainException>(() => revision.AddLink(40, 10)); // loop
        Should.Throw<DomainException>(() => revision.AddLink(10, 10));
    }

    [Fact]
    public void Removing_an_operation_drops_its_links()
    {
        var (_, revision) = Build();
        revision.AddLink(10, 30);
        revision.RemoveOperation(
            revision.Operations.Single(routingOperation => routingOperation.OperationNumber == 30).Id);
        revision.Links.ShouldBeEmpty();
    }

    [Fact]
    public void Quality_checkpoint_limits()
    {
        var (_, revision) = Build();
        var operation = revision.Operations.First();
        var qualityCheckpoint = operation.AddCheckpoint(new QualityCheckpointData(
            null,
            "Diameter",
            CheckpointType.Variable,
            10m,
            9.9m,
            10.1m));
        qualityCheckpoint.IsWithinLimits(10.05m).ShouldBeTrue();
        qualityCheckpoint.IsWithinLimits(10.2m).ShouldBeFalse();
        Should.Throw<DomainException>(() => operation.AddCheckpoint(new QualityCheckpointData(
            null,
            "Bad",
            CheckpointType.Variable,
            10m,
            11m,
            9m)));
    }

    [Fact]
    public void Selection_prefers_most_specific_scope_and_excludes_rework()
    {
        var plant = Guid.NewGuid();
        Routing Release(Routing routing, RoutingRevision revision)
        {
            revision.Submit("e", EngineeringFixtures.Now.AddDays(-1));
            routing.ReleaseRevision(revision.Id, "q", EngineeringFixtures.Now.AddDays(-1), null);
            return routing;
        }
        var (otherRouting, groupRevision) = Build(code: "G");
        var global = Release(otherRouting, groupRevision);
        var (routingValue, previous) = Build(scope: new RoutingScope(PlantId: plant), code: "P");
        Release(routingValue, previous);
        var (reworkRouting, reworkRevision) = Build(RoutingType.Rework, code: "RW");
        Release(reworkRouting, reworkRevision);
        var (small, sourceRevision) = Build(
            scope: new RoutingScope(PlantId: plant, MaxLotSize: 5),
            alternative: 1,
            code: "S");
        Release(small, sourceRevision);

        var at = EngineeringFixtures.Now;
        RoutingSelector.Select(
            [global, routingValue, reworkRouting, small],
            new RoutingSelectionCriteria(Product, at, plant, Quantity: 100))!.Value.Routing.Code.ShouldBe("P");
        RoutingSelector.Select(
            [global, routingValue, reworkRouting, small],
            new RoutingSelectionCriteria(Product, at, null))!.Value.Routing.Code.ShouldBe("G");
        RoutingSelector.Select(
            [global, routingValue, reworkRouting, small],
            new RoutingSelectionCriteria(Product, at, Type: RoutingType.Rework))!.Value.Routing.Code.ShouldBe("RW");
        RoutingSelector
            .Select([routingValue], new RoutingSelectionCriteria(Product, at.AddDays(-5), plant))
            .ShouldBeNull();
    }
}

public class ChangeOrderTests
{
    private static readonly Guid Product = Guid.NewGuid(), Mat = Guid.NewGuid();

    private static (ChangeOrder Co, Bom Bom, BomRevision RevA, BomRevision RevB) Setup()
    {
        var (bom, revisionA) = EngineeringFixtures.Released(
            Product,
            1m,
            100m,
            new BomItemData(10, Mat, 1m, EngineeringFixtures.Pc));
        var revisionB = bom.AddRevision("B", "Increase quantity", null, revisionA.Id);
        var changeOrder = new ChangeOrder(
            "ECO-2026-0001",
            "Increase quantity",
            "Customer asked for two",
            ChangeReason.CustomerRequest,
            ChangePriority.High,
            "alice");
        changeOrder.AddApprovalStep("Engineering review");
        changeOrder.AddApprovalStep("Quality review");
        ChangeOrderCoordinator.AddBomRevision(changeOrder, bom, revisionB, null);
        return (changeOrder, bom, revisionA, revisionB);
    }

    [Fact]
    public void Full_workflow_releases_revisions_and_issues_a_notice()
    {
        var (changeOrder, bom, revisionA, revisionB) = Setup();
        Should.Throw<DomainException>(() => revisionB.Submit(
            "alice",
            EngineeringFixtures.Now)); // controlled by the ECO

        ChangeOrderCoordinator.Submit(changeOrder, [revisionB], "alice", EngineeringFixtures.Now);
        revisionB.Status.ShouldBe(RevisionStatus.InReview);
        Should.Throw<DomainException>(() => bom.ReleaseRevision(revisionB.Id, "bob", EngineeringFixtures.Now, null));

        Should.Throw<DomainException>(() => changeOrder.Approve("alice", EngineeringFixtures.Now, null)); // requester
        changeOrder.Approve("bob", EngineeringFixtures.Now, null).ShouldBeFalse();
        changeOrder.CurrentStep!.StepName.ShouldBe("Quality review");
        Should.Throw<DomainException>(() => changeOrder.Approve(
            "bob",
            EngineeringFixtures.Now,
            null)); // second step, same person
        changeOrder.Approve("carol", EngineeringFixtures.Now, "ok").ShouldBeTrue();
        changeOrder.Status.ShouldBe(ChangeOrderStatus.Approved);

        ChangeOrderCoordinator.Implement(
            changeOrder,
            [(bom, revisionB)],
            [],
            "bob",
            EngineeringFixtures.Now,
            "ECN-2026-0001",
            null);
        changeOrder.Status.ShouldBe(ChangeOrderStatus.Implemented);
        changeOrder.NoticeNumber.ShouldBe("ECN-2026-0001");
        revisionB.Status.ShouldBe(RevisionStatus.Released);
        revisionA.Status.ShouldBe(RevisionStatus.Superseded);
        bom.EffectiveRevision(EngineeringFixtures.Now)!.Id.ShouldBe(revisionB.Id);
    }

    [Fact]
    public void Planned_future_date_becomes_the_effective_date()
    {
        var (changeOrder, bom, revisionA, revisionB) = Setup();
        var planned = EngineeringFixtures.Now.AddDays(30);
        changeOrder.Update(
            changeOrder.Title,
            changeOrder.Description,
            changeOrder.Reason,
            changeOrder.Priority,
            planned,
            null,
            StockDisposition.UseUp);
        ChangeOrderCoordinator.Submit(changeOrder, [revisionB], "alice", EngineeringFixtures.Now);
        changeOrder.Approve("bob", EngineeringFixtures.Now, null);
        changeOrder.Approve("carol", EngineeringFixtures.Now, null);
        ChangeOrderCoordinator.Implement(
            changeOrder,
            [(bom, revisionB)],
            [],
            "carol",
            EngineeringFixtures.Now,
            "ECN-2026-0002",
            "Use up stock");

        bom.EffectiveRevision(EngineeringFixtures.Now.AddDays(1))!.Id.ShouldBe(revisionA.Id);
        bom.EffectiveRevision(planned)!.Id.ShouldBe(revisionB.Id);
    }

    [Fact]
    public void Return_reject_and_cancel_hand_revisions_back()
    {
        var (changeOrder, _, _, revisionB) = Setup();
        ChangeOrderCoordinator.Submit(changeOrder, [revisionB], "alice", EngineeringFixtures.Now);
        ChangeOrderCoordinator.ReturnForRework(changeOrder, [revisionB], "bob", EngineeringFixtures.Now, "Add drawing");
        changeOrder.Status.ShouldBe(ChangeOrderStatus.Draft);
        revisionB.Status.ShouldBe(RevisionStatus.Draft);
        revisionB.ChangeOrderId.ShouldBe(changeOrder.Id); // still part of the ECO for rework

        ChangeOrderCoordinator.Submit(changeOrder, [revisionB], "alice", EngineeringFixtures.Now);
        ChangeOrderCoordinator.Reject(changeOrder, [revisionB], "bob", EngineeringFixtures.Now, "Not needed");
        changeOrder.Status.ShouldBe(ChangeOrderStatus.Rejected);
        revisionB.Status.ShouldBe(RevisionStatus.Draft);
        revisionB.ChangeOrderId.ShouldBeNull();
        Should.Throw<DomainException>(() => changeOrder.Cancel("alice", EngineeringFixtures.Now, "x"));
    }

    [Fact]
    public void Submission_needs_items_steps_and_description()
    {
        var changeOrder = new ChangeOrder(
            "ECO-2026-0003",
            "Empty",
            null,
            ChangeReason.DesignChange,
            ChangePriority.Low,
            "alice");
        Should.Throw<DomainException>(() => changeOrder.Submit("alice", EngineeringFixtures.Now));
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
        var manufacturingResource = new ManufacturingResource(
            "CNC-GRP",
            "CNC group",
            ResourceType.Machine,
            Guid.NewGuid());
        manufacturingResource.Update("CNC group", null, ResourceType.Machine, null, null, 3, 16m, 85m, 45m, "eur");
        manufacturingResource.CapacityHoursPerDay.ShouldBe(40.8m);
        manufacturingResource.CurrencyCode.ShouldBe("EUR");
        Should.Throw<DomainException>(() => manufacturingResource.Update(
            "x",
            null,
            ResourceType.Machine,
            null,
            null,
            1,
            25m,
            100m,
            null,
            null));
        Should.Throw<DomainException>(() => manufacturingResource.Update(
            "x",
            null,
            ResourceType.Machine,
            null,
            null,
            1,
            8m,
            100m,
            10m,
            null));
    }
}
