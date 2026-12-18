using MES.Domain.Common;
using MES.Domain.MasterData;
using MES.Domain.Organization;

namespace MES.UnitTests.Domain;

public class UomConverterTests
{
    private static readonly Guid Mg = Guid.NewGuid(), G = Guid.NewGuid(), Kg = Guid.NewGuid(), T = Guid.NewGuid(), Pc = Guid.NewGuid();

    private static UomConverter Converter()
    {
        return new([
            new UomConversion(Mg, G, 0.001m),
            new UomConversion(G, Kg, 0.001m),
            new UomConversion(T, Kg, 1000m),
        ]);
    }

    [Fact]
    public void Direct_inverse_and_chained_conversions()
    {
        var uomConverter = Converter();
        uomConverter.Convert(2500m, G, Kg).ShouldBe(2.5m);
        uomConverter.Convert(2.5m, Kg, G).ShouldBe(2500m);
        uomConverter.Convert(2500m, Mg, Kg).ShouldBe(0.0025m);
        uomConverter.Convert(1m, T, Mg).ShouldBe(1_000_000_000m);
        uomConverter.FindFactor(Kg, Kg).ShouldBe(1m);
    }

    [Fact]
    public void Rounding_and_unconnected_units()
    {
        var uomConverter = Converter();
        uomConverter.Convert(1234.5678m, G, Kg, 3).ShouldBe(1.235m);
        uomConverter.FindFactor(Kg, Pc).ShouldBeNull();
        Should.Throw<DomainException>(() => uomConverter.Convert(1, Kg, Pc));
    }

    [Fact]
    public void Conversion_factor_must_be_positive()
    {
        Should.Throw<DomainException>(() => new UomConversion(G, Kg, 0m));
    }
}

public class ProductRevisionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static Product NewProduct()
    {
        return new("eng-100", "Engine", null, null, Guid.NewGuid(), null, IndustryType.Automotive);
    }

    [Fact]
    public void Codes_are_normalized()
    {
        NewProduct().Code.ShouldBe("ENG-100");
    }

    [Fact]
    public void Full_lifecycle_with_supersede()
    {
        var product = NewProduct();
        var productRevision = product.AddRevision("A", "Initial release", null);
        productRevision.Status.ShouldBe(RevisionStatus.Draft);
        productRevision.Submit("engineer", Now);
        productRevision.Status.ShouldBe(RevisionStatus.InReview);
        product.ReleaseRevision(productRevision.Id, "quality", Now, "ok");
        productRevision.Status.ShouldBe(RevisionStatus.Released);
        productRevision.EffectiveFrom.ShouldBe(Now);
        product.ReleasedRevision.ShouldBe(productRevision);

        var otherProductRevision = product.AddRevision("B", "New bore size", Now.AddDays(7));
        otherProductRevision.Submit("engineer", Now);
        product.ReleaseRevision(otherProductRevision.Id, "quality", Now.AddDays(1), null);
        product.ReleasedRevision.ShouldBe(otherProductRevision);
        productRevision.Status.ShouldBe(RevisionStatus.Superseded);
        productRevision.EffectiveTo.ShouldBe(Now.AddDays(7));

        otherProductRevision.MakeObsolete(Now.AddDays(30));
        otherProductRevision.Status.ShouldBe(RevisionStatus.Obsolete);
    }

    [Fact]
    public void Submitter_cannot_approve_or_reject()
    {
        var product = NewProduct();
        var productRevision = product.AddRevision("A", "Initial", null);
        productRevision.Submit("Engineer", Now);
        Should
            .Throw<DomainException>(() => product.ReleaseRevision(productRevision.Id, "engineer", Now, null)).Message
            .ShouldContain("Segregation of duties");
        Should
            .Throw<DomainException>(() => productRevision.Reject("ENGINEER", Now, "no")).Message
            .ShouldContain("Segregation of duties");
    }

    [Fact]
    public void Only_one_open_revision_and_unique_codes()
    {
        var product = NewProduct();
        product.AddRevision("A", "x", null);
        Should.Throw<DomainException>(() => product.AddRevision("B", "y", null));
        var secondProduct = NewProduct();
        var productRevision = secondProduct.AddRevision("A", "x", null);
        productRevision.Submit("e", Now);
        productRevision.Reject("q", Now, "Missing drawing");
        Should.Throw<DomainException>(() => secondProduct.AddRevision("a", "again", null));
        secondProduct.AddRevision("A2", "fixed", null).Status.ShouldBe(RevisionStatus.Draft);
    }

    [Fact]
    public void Draft_needs_change_description_and_cannot_be_released_directly()
    {
        var product = NewProduct();
        var productRevision = product.AddRevision("A", null, null);
        Should.Throw<DomainException>(() => productRevision.Submit("e", Now));
        Should.Throw<DomainException>(() => product.ReleaseRevision(productRevision.Id, "q", Now, null));
        productRevision.Edit("described", null);
        productRevision.Submit("e", Now);
        Should.Throw<DomainException>(() => productRevision.Edit("late edit", null));
    }

    [Fact]
    public void Variants_have_unique_codes()
    {
        var product = NewProduct();
        product.AddVariant("red", "Red", null, "Color=Red");
        Should.Throw<DomainException>(() => product.AddVariant("RED", "Red again", null, null));
    }
}

public class MaterialTests
{
    private static Material NewMaterial()
    {
        return new("rm-01", "Steel bar", null, MaterialType.RawMaterial, Guid.NewGuid(), null, true, false, null, null);
    }

    [Theory]
    [InlineData(MaterialStatus.Active, true)]
    [InlineData(MaterialStatus.Obsolete, true)]
    [InlineData(MaterialStatus.Blocked, false)]
    public void Transitions_from_draft(MaterialStatus target, bool allowed)
    {
        var material = NewMaterial();
        if (allowed)
        {
            material.ChangeStatus(target);
            material.Status.ShouldBe(target);
        }
        else
        {
            Should.Throw<DomainException>(() => material.ChangeStatus(target));
        }
    }

    [Fact]
    public void Obsolete_is_final_and_base_unit_locks_after_draft()
    {
        var material = NewMaterial();
        material.ChangeStatus(MaterialStatus.Active);
        Should
            .Throw<DomainException>(() => material.Update(
                "Steel",
                null,
                MaterialType.RawMaterial,
                Guid.NewGuid(),
                null,
                true,
                false,
                null,
                null))
            .Message
            .ShouldContain("base unit");
        material.ChangeStatus(MaterialStatus.Blocked);
        material.ChangeStatus(MaterialStatus.Active);
        material.ChangeStatus(MaterialStatus.Obsolete);
        Should.Throw<DomainException>(() => material.ChangeStatus(MaterialStatus.Active));
        Should.Throw<DomainException>(() => material.Update(
            "x",
            null,
            MaterialType.RawMaterial,
            material.BaseUomId,
            null,
            false,
            false,
            null,
            null));
    }

    [Fact]
    public void Shelf_life_must_be_positive()
    {
        Should.Throw<DomainException>(() => new Material(
            "RM-2",
            "x",
            null,
            MaterialType.RawMaterial,
            Guid.NewGuid(),
            null,
            false,
            false,
            0,
            null));
    }
}
