using System.Buffers.Binary;
using MES.Domain.Common;
using MES.Domain.Models3D;
using MES.Models3D;

namespace MES.UnitTests.Models3D;

public class Model3DTests
{
    private static Model3D NewModel()
    {
        return new Model3D("pump-1", "Pump", null, "A", "pump.glb", 1000, new string('a', 64), DemoModelFactory.PartNames);
    }

    // ---- GLB inspection -------------------------------------------------------------------------

    [Fact]
    public void The_demo_model_is_a_valid_glb_with_every_part_named()
    {
        var inspection = GlbReader.Inspect(DemoModelFactory.CreatePumpGlb());

        inspection.PartNames.ShouldBe(DemoModelFactory.PartNames);
        inspection.MeshCount.ShouldBe(8);
        inspection.PartNames.ShouldContain(DemoModelFactory.ShaftPartName);
    }

    [Fact]
    public void A_file_that_is_not_a_glb_is_refused()
    {
        var notAModel = "this is a STEP file"u8.ToArray().Concat(new byte[40]).ToArray();

        Should.Throw<DomainException>(() => GlbReader.Inspect(notAModel)).Message.ShouldContain("not a GLB");
    }

    [Fact]
    public void A_truncated_glb_is_refused_because_its_length_does_not_match()
    {
        var file = DemoModelFactory.CreatePumpGlb();

        Should.Throw<DomainException>(() => GlbReader.Inspect(file.AsSpan(0, file.Length - 10))).Message.ShouldContain("damaged");
    }

    [Fact]
    public void A_glb_of_another_version_is_refused()
    {
        var file = DemoModelFactory.CreatePumpGlb();
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), 1);

        Should.Throw<DomainException>(() => GlbReader.Inspect(file)).Message.ShouldContain("version");
    }

    [Fact]
    public void A_file_that_is_too_small_is_refused()
    {
        Should.Throw<DomainException>(() => GlbReader.Inspect(new byte[5]));
    }

    // ---- model, links and annotations -----------------------------------------------------------

    [Fact]
    public void The_code_is_normalized_and_the_part_list_is_kept()
    {
        var model = NewModel();

        model.Code.ShouldBe("PUMP-1");
        model.PartNameList.Count.ShouldBe(8);
        model.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void A_model_cannot_be_linked_twice_to_the_same_item()
    {
        var model = NewModel();
        model.Link(Model3DTargetKind.Operation, "rt-1/10");

        Should.Throw<DomainException>(() => model.Link(Model3DTargetKind.Operation, "RT-1/10"));
        model.Link(Model3DTargetKind.Machine, "RT-1/10");
        model.Links.Count.ShouldBe(2);
        model.Links.First().TargetCode.ShouldBe("RT-1/10");
    }

    [Fact]
    public void An_annotation_normalizes_positions_and_must_name_an_existing_part()
    {
        var model = NewModel();

        var annotation = model.AddAnnotation(1, "Fit shaft", "Push in", " 0 , 1.50 ,2", DemoModelFactory.ShaftPartName, "3,2,1", "0,0,0");

        annotation.AnchorPosition.ShouldBe("0,1.5,2");
        Should.Throw<DomainException>(() => model.AddAnnotation(2, "Bad", null, null, "NO-SUCH-PART", null, null))
            .Message.ShouldContain("no part named");
    }

    [Theory]
    [InlineData("1,2")]
    [InlineData("a,b,c")]
    [InlineData("1,2,NaN")]
    public void A_position_must_be_three_numbers(string text)
    {
        var model = NewModel();

        Should.Throw<DomainException>(() => model.AddAnnotation(1, "Step", null, text, null, null, null));
    }

    [Fact]
    public void A_step_number_outside_the_range_is_refused()
    {
        var model = NewModel();

        Should.Throw<DomainException>(() => model.AddAnnotation(1000, "Step", null, null, null, null, null));
        Should.Throw<DomainException>(() => model.AddAnnotation(-1, "Step", null, null, null, null, null));
    }

    [Fact]
    public void An_annotation_can_be_changed_and_removed()
    {
        var model = NewModel();
        var annotation = model.AddAnnotation(1, "Fit shaft", null, null, null, null, null);

        model.UpdateAnnotation(annotation.Id, 2, "Fit the shaft", "Carefully", null, DemoModelFactory.CoverPartName, null, null);
        model.Annotations.Single().StepNumber.ShouldBe(2);
        model.Annotations.Single().HighlightPart.ShouldBe(DemoModelFactory.CoverPartName);
        model.RemoveAnnotation(annotation.Id);

        model.Annotations.ShouldBeEmpty();
        Should.Throw<DomainException>(() => model.RemoveAnnotation(annotation.Id));
    }

    [Fact]
    public void Replacing_the_file_updates_the_facts_about_the_file()
    {
        var model = NewModel();

        model.ReplaceFile("pump-b.glb", 2000, new string('b', 64), ["ONLY_PART"], "B");

        model.Revision.ShouldBe("B");
        model.SizeBytes.ShouldBe(2000);
        model.PartNameList.ShouldBe(["ONLY_PART"]);
    }
}
