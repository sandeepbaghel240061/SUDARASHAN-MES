using MES.Domain.Common;
using MES.Domain.MasterData;
using MES.Domain.Organization;

namespace MES.UnitTests.Domain;

public class UomConverterTests
{
    private static readonly Guid Mg = Guid.NewGuid(), G = Guid.NewGuid(), Kg = Guid.NewGuid(), T = Guid.NewGuid(), Pc = Guid.NewGuid();

    private static UomConverter Converter() => new([
        new UomConversion(Mg, G, 0.001m),
        new UomConversion(G, Kg, 0.001m),
        new UomConversion(T, Kg, 1000m),
    ]);

    [Fact]
    public void Direct_inverse_and_chained_conversions()
    {
        var c = Converter();
        c.Convert(2500m, G, Kg).ShouldBe(2.5m);
        c.Convert(2.5m, Kg, G).ShouldBe(2500m);
        c.Convert(2500m, Mg, Kg).ShouldBe(0.0025m);
        c.Convert(1m, T, Mg).ShouldBe(1_000_000_000m);
        c.FindFactor(Kg, Kg).ShouldBe(1m);
    }

    [Fact]
    public void Rounding_and_unconnected_units()
    {
        var c = Converter();
        c.Convert(1234.5678m, G, Kg, 3).ShouldBe(1.235m);
        c.FindFactor(Kg, Pc).ShouldBeNull();
        Should.Throw<DomainException>(() => c.Convert(1, Kg, Pc));
    }

    [Fact]
    public void Conversion_factor_must_be_positive()
        => Should.Throw<DomainException>(() => new UomConversion(G, Kg, 0m));
}

public class ProductRevisionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static Product NewProduct() => new("eng-100", "Engine", null, null, Guid.NewGuid(), null, IndustryType.Automotive);

    [Fact]
    public void Codes_are_normalized()
        => NewProduct().Code.ShouldBe("ENG-100");

    [Fact]
    public void Full_lifecycle_with_supersede()
    {
        var p = NewProduct();
        var a = p.AddRevision("A", "Initial release", null);
        a.Status.ShouldBe(RevisionStatus.Draft);
        a.Submit("engineer", Now);
        a.Status.ShouldBe(RevisionStatus.InReview);
        p.ReleaseRevision(a.Id, "quality", Now, "ok");
        a.Status.ShouldBe(RevisionStatus.Released);
        a.EffectiveFrom.ShouldBe(Now);
        p.ReleasedRevision.ShouldBe(a);

        var b = p.AddRevision("B", "New bore size", Now.AddDays(7));
        b.Submit("engineer", Now);
        p.ReleaseRevision(b.Id, "quality", Now.AddDays(1), null);
        p.ReleasedRevision.ShouldBe(b);
        a.Status.ShouldBe(RevisionStatus.Superseded);
        a.EffectiveTo.ShouldBe(Now.AddDays(7));

        b.MakeObsolete(Now.AddDays(30));
        b.Status.ShouldBe(RevisionStatus.Obsolete);
    }

    [Fact]
    public void Submitter_cannot_approve_or_reject()
    {
        var p = NewProduct();
        var a = p.AddRevision("A", "Initial", null);
        a.Submit("Engineer", Now);
        Should.Throw<DomainException>(() => p.ReleaseRevision(a.Id, "engineer", Now, null)).Message.ShouldContain("Segregation of duties");
        Should.Throw<DomainException>(() => a.Reject("ENGINEER", Now, "no")).Message.ShouldContain("Segregation of duties");
    }

    [Fact]
    public void Only_one_open_revision_and_unique_codes()
    {
        var p = NewProduct();
        p.AddRevision("A", "x", null);
        Should.Throw<DomainException>(() => p.AddRevision("B", "y", null));
        var p2 = NewProduct();
        var a = p2.AddRevision("A", "x", null);
        a.Submit("e", Now);
        a.Reject("q", Now, "Missing drawing");
        Should.Throw<DomainException>(() => p2.AddRevision("a", "again", null));
        p2.AddRevision("A2", "fixed", null).Status.ShouldBe(RevisionStatus.Draft);
    }

    [Fact]
    public void Draft_needs_change_description_and_cannot_be_released_directly()
    {
        var p = NewProduct();
        var a = p.AddRevision("A", null, null);
        Should.Throw<DomainException>(() => a.Submit("e", Now));
        Should.Throw<DomainException>(() => p.ReleaseRevision(a.Id, "q", Now, null));
        a.Edit("described", null);
        a.Submit("e", Now);
        Should.Throw<DomainException>(() => a.Edit("late edit", null));
    }

    [Fact]
    public void Variants_have_unique_codes()
    {
        var p = NewProduct();
        p.AddVariant("red", "Red", null, "Color=Red");
        Should.Throw<DomainException>(() => p.AddVariant("RED", "Red again", null, null));
    }
}

public class MaterialTests
{
    private static Material NewMaterial() => new("rm-01", "Steel bar", null, MaterialType.RawMaterial, Guid.NewGuid(), null, true, false, null, null);

    [Theory]
    [InlineData(MaterialStatus.Active, true)]
    [InlineData(MaterialStatus.Obsolete, true)]
    [InlineData(MaterialStatus.Blocked, false)]
    public void Transitions_from_draft(MaterialStatus target, bool allowed)
    {
        var m = NewMaterial();
        if (allowed) { m.ChangeStatus(target); m.Status.ShouldBe(target); }
        else Should.Throw<DomainException>(() => m.ChangeStatus(target));
    }

    [Fact]
    public void Obsolete_is_final_and_base_unit_locks_after_draft()
    {
        var m = NewMaterial();
        m.ChangeStatus(MaterialStatus.Active);
        Should.Throw<DomainException>(() => m.Update("Steel", null, MaterialType.RawMaterial, Guid.NewGuid(), null, true, false, null, null))
            .Message.ShouldContain("base unit");
        m.ChangeStatus(MaterialStatus.Blocked);
        m.ChangeStatus(MaterialStatus.Active);
        m.ChangeStatus(MaterialStatus.Obsolete);
        Should.Throw<DomainException>(() => m.ChangeStatus(MaterialStatus.Active));
        Should.Throw<DomainException>(() => m.Update("x", null, MaterialType.RawMaterial, m.BaseUomId, null, false, false, null, null));
    }

    [Fact]
    public void Shelf_life_must_be_positive()
        => Should.Throw<DomainException>(() => new Material("RM-2", "x", null, MaterialType.RawMaterial, Guid.NewGuid(), null, false, false, 0, null));
}
