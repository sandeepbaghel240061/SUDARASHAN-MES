using MES.Infrastructure.Seeding;
using MES.Models3D;

namespace MES.UnitTests.ModelDefects;

public class DemoSampleModelTests
{
    private static string SampleFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SUDARASHAN-MES.sln")))
        {
            directory = directory.Parent;
        }
        return Path.Combine(directory!.FullName, "tools", "sample-models", "models");
    }

    [Theory]
    [InlineData("centrifugal-pump-assembly.glb", 14)]
    [InlineData("two-stage-gearbox.glb", 13)]
    [InlineData("clamping-fixture.glb", 12)]
    public void The_demo_seeder_reads_the_same_parts_as_the_model_checker_and_a_marker_for_each(string fileName, int expectedParts)
    {
        var bytes = File.ReadAllBytes(Path.Combine(SampleFolder(), fileName));

        var markers = DemoModelDefectSeeder.ReadMarkerPositions(bytes, out var seederParts, out _);
        var checkerParts = GlbReader.Inspect(bytes).PartNames;

        seederParts.ShouldBe(checkerParts);
        seederParts.Count.ShouldBe(expectedParts);
        markers.Count.ShouldBe(expectedParts);
        markers.Values.ShouldAllBe(position => position.Split(',').Length == 3);
    }
}
