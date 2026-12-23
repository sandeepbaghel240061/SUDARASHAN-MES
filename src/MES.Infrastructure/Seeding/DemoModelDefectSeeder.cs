using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using MES.Application.Abstractions;
using MES.Domain.ModelDefects;
using MES.Domain.Models3D;
using MES.Domain.Quality;
using MES.Infrastructure.Persistence;
using MES.Shared.Help;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Seeding;

/// <summary>
/// Demo data for quality defects on 3D models: the three sample assemblies (pump, gearbox, clamping fixture), a few
/// part mappings, demo defect types and about fifteen defects spread over the last two weeks, so that the heat-map
/// and the Pareto chart show something at once. All codes start with DEMO- so a reset removes them.
/// </summary>
internal static class DemoModelDefectSeeder
{
    public const string DefectNumberPrefix = "MDF-DEMO-";

    private sealed record SampleModel(string Code, string Name, string ResourceFile);

    private static readonly SampleModel[] SampleModels =
    [
        new(DemoDataSet.SamplePumpModelCode, "Centrifugal pump assembly (sample, demo)", "centrifugal-pump-assembly.glb"),
        new(DemoDataSet.SampleGearboxModelCode, "Two-stage gearbox (sample, demo)", "two-stage-gearbox.glb"),
        new(DemoDataSet.SampleFixtureModelCode, "Clamping fixture (sample, demo)", "clamping-fixture.glb"),
    ];

    private sealed record DefectCodeSeed(string Code, string Name, string Category, DefectSeverity Severity);

    private static readonly DefectCodeSeed[] DefectCodeSeeds =
    [
        new(DemoDataSet.DefectScratchCode, "Scratch (demo)", "Surface", DefectSeverity.Minor),
        new(DemoDataSet.DefectDentCode, "Dent (demo)", "Surface", DefectSeverity.Major),
        new(DemoDataSet.DefectCrackCode, "Crack (demo)", "Material", DefectSeverity.Critical),
        new(DemoDataSet.DefectLeakCode, "Leak (demo)", "Function", DefectSeverity.Major),
        new(DemoDataSet.DefectDimensionCode, "Dimension out of tolerance (demo)", "Dimension", DefectSeverity.Major),
    ];

    private sealed record DefectSeed(
        string ModelCode,
        string PartName,
        string DefectCode,
        decimal Quantity,
        int DaysAgo,
        string OrderNumber,
        string LotNumber,
        string? SerialNumber,
        string Notes,
        bool Resolved = false);

    private static readonly DefectSeed[] DefectSeeds =
    [
        new(DemoDataSet.SamplePumpModelCode, "Pump housing", DemoDataSet.DefectScratchCode, 1, 12, "DEMO-PO-1001", "DEMO-LOT-A", "DEMO-SN-0001", "Scratch from the fixture while loading."),
        new(DemoDataSet.SamplePumpModelCode, "Pump housing", DemoDataSet.DefectScratchCode, 1, 9, "DEMO-PO-1001", "DEMO-LOT-A", "DEMO-SN-0002", "Scratch near the inlet flange.", true),
        new(DemoDataSet.SamplePumpModelCode, "Pump housing", DemoDataSet.DefectDentCode, 2, 6, "DEMO-PO-1002", "DEMO-LOT-B", "DEMO-SN-0007", "Dent from the stacking of housings."),
        new(DemoDataSet.SamplePumpModelCode, "Pump housing", DemoDataSet.DefectCrackCode, 1, 3, "DEMO-PO-1002", "DEMO-LOT-B", "DEMO-SN-0009", "Hairline crack found at the dye penetrant check."),
        new(DemoDataSet.SamplePumpModelCode, "Impeller", DemoDataSet.DefectDimensionCode, 3, 8, "DEMO-PO-1001", "DEMO-LOT-A", null, "Vane thickness below the lower limit."),
        new(DemoDataSet.SamplePumpModelCode, "Impeller", DemoDataSet.DefectScratchCode, 1, 2, "DEMO-PO-1002", "DEMO-LOT-B", "DEMO-SN-0011", "Handling mark on a vane."),
        new(DemoDataSet.SamplePumpModelCode, "Shaft seal", DemoDataSet.DefectLeakCode, 1, 10, "DEMO-PO-1001", "DEMO-LOT-A", "DEMO-SN-0003", "Seal leaks at the pressure test."),
        new(DemoDataSet.SamplePumpModelCode, "Shaft seal", DemoDataSet.DefectLeakCode, 1, 5, "DEMO-PO-1002", "DEMO-LOT-B", "DEMO-SN-0008", "Seal leaks at the pressure test."),
        new(DemoDataSet.SamplePumpModelCode, "Shaft seal", DemoDataSet.DefectLeakCode, 1, 1, "DEMO-PO-1002", "DEMO-LOT-B", "DEMO-SN-0012", "Seal fitted without lubricant."),
        new(DemoDataSet.SamplePumpModelCode, "Cover bolt 2", DemoDataSet.DefectDimensionCode, 1, 4, "DEMO-PO-1002", "DEMO-LOT-B", "DEMO-SN-0008", "Thread gauge no-go does not enter."),
        new(DemoDataSet.SampleGearboxModelCode, "Output gear", DemoDataSet.DefectDimensionCode, 2, 7, "DEMO-PO-2001", "DEMO-LOT-C", null, "Tooth width out of tolerance."),
        new(DemoDataSet.SampleGearboxModelCode, "Output gear", DemoDataSet.DefectDimensionCode, 1, 2, "DEMO-PO-2001", "DEMO-LOT-C", null, "Tooth width out of tolerance."),
        new(DemoDataSet.SampleGearboxModelCode, "Housing cover plate", DemoDataSet.DefectScratchCode, 1, 11, "DEMO-PO-2001", "DEMO-LOT-C", null, "Scratch on the sealing face."),
        new(DemoDataSet.SampleFixtureModelCode, "Locating pin left", DemoDataSet.DefectDimensionCode, 1, 6, "DEMO-PO-3001", "DEMO-LOT-D", null, "Pin diameter worn below the limit."),
        new(DemoDataSet.SampleFixtureModelCode, "Clamp pad", DemoDataSet.DefectDentCode, 1, 3, "DEMO-PO-3001", "DEMO-LOT-D", null, "Pad damaged by a dropped workpiece."),
    ];

    /// <summary>The reason code of the shared catalog that fits each demo defect type.</summary>
    private static string ReasonFor(string defectCode) => defectCode switch
    {
        DemoDataSet.DefectScratchCode or DemoDataSet.DefectDentCode => "DEF-SURFACE",
        DemoDataSet.DefectDimensionCode => "DEF-DIMENSION",
        DemoDataSet.DefectCrackCode => "MAT-SUPPLIER-DEFECT",
        _ => "DEF-FUNCTION",
    };

    /// <summary>Mappings of sample parts: part name, kind, code. Skipped when the target does not exist.</summary>
    private static readonly (string ModelCode, string PartName, ComponentTargetKind Kind, string TargetCode)[] MappingSeeds =
    [
        (DemoDataSet.SamplePumpModelCode, "Pump housing", ComponentTargetKind.BomComponent, DemoDataSet.SteelBarMaterialCode),
        (DemoDataSet.SamplePumpModelCode, "Impeller", ComponentTargetKind.BomComponent, DemoDataSet.SteelBarMaterialCode),
        (DemoDataSet.SamplePumpModelCode, "Shaft seal", ComponentTargetKind.BomComponent, DemoDataSet.SealMaterialCode),
        (DemoDataSet.SampleGearboxModelCode, "Gearbox housing base", ComponentTargetKind.BomComponent, DemoDataSet.SteelBarMaterialCode),
        (DemoDataSet.SampleFixtureModelCode, "Fixture base plate", ComponentTargetKind.MachinePart, DemoDataSet.SampleMachineCode),
    ];

    public static async Task SeedAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        var models = new Dictionary<string, (Model3D Model, Dictionary<string, string> MarkerPositions)>();
        foreach (var sample in SampleModels)
        {
            var existing = await dbContext.Models3D.FirstOrDefaultAsync(model => model.Code == sample.Code, cancellationToken);
            var markerPositions = ReadMarkerPositions(ReadSampleBytes(sample.ResourceFile), out var partNames, out var bytes);
            if (existing is null)
            {
                existing = new Model3D(
                    sample.Code,
                    sample.Name,
                    "Sample assembly from tools/sample-models, used by the 3D defect demo.",
                    "A",
                    sample.ResourceFile,
                    bytes.LongLength,
                    Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                    partNames);
                dbContext.Models3D.Add(existing);
                dbContext.Model3DContents.Add(new Model3DContent(existing.Id, bytes));
            }
            models[sample.Code] = (existing, markerPositions);
        }

        var defectCodes = new Dictionary<string, DefectCode>();
        foreach (var seed in DefectCodeSeeds)
        {
            var defectCode = await dbContext.DefectCodes.FirstOrDefaultAsync(existing => existing.Code == seed.Code, cancellationToken);
            if (defectCode is null)
            {
                defectCode = new DefectCode(seed.Code, seed.Name, seed.Category, seed.Severity, "Demo defect type for the 3D defect examples.");
                dbContext.DefectCodes.Add(defectCode);
            }
            defectCodes[seed.Code] = defectCode;
        }
        await ReasonCodeSeeding.AddMissingDefaultsAsync(dbContext, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await AddMappingsAsync(dbContext, models, cancellationToken);
        await AddDefectsAsync(dbContext, models, defectCodes, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task AddMappingsAsync(
        MesDbContext dbContext,
        Dictionary<string, (Model3D Model, Dictionary<string, string> MarkerPositions)> models,
        CancellationToken cancellationToken)
    {
        foreach (var seed in MappingSeeds)
        {
            var model = models[seed.ModelCode].Model;
            var alreadyMapped = await dbContext.ModelComponentMappings.AnyAsync(
                mapping => mapping.Model3DId == model.Id && mapping.PartName == seed.PartName && mapping.TargetKind == seed.Kind,
                cancellationToken);
            if (alreadyMapped)
            {
                continue;
            }
            var targetName = seed.Kind == ComponentTargetKind.BomComponent
                ? await dbContext.Materials.Where(material => material.Code == seed.TargetCode).Select(material => material.Name).FirstOrDefaultAsync(cancellationToken)
                : await dbContext.Machines.Where(machine => machine.Code == seed.TargetCode).Select(machine => machine.Name).FirstOrDefaultAsync(cancellationToken);
            if (targetName is null)
            {
                continue;
            }
            dbContext.ModelComponentMappings.Add(new ModelComponentMapping(
                model.Id, seed.PartName, seed.Kind, seed.TargetCode, targetName, ComponentMappingSource.Manual, "Demo mapping"));
        }
    }

    private static async Task AddDefectsAsync(
        MesDbContext dbContext,
        Dictionary<string, (Model3D Model, Dictionary<string, string> MarkerPositions)> models,
        Dictionary<string, DefectCode> defectCodes,
        CancellationToken cancellationToken)
    {
        var alreadySeeded = await dbContext.ModelDefects.AnyAsync(defect => defect.Number.StartsWith(DefectNumberPrefix), cancellationToken);
        if (alreadySeeded)
        {
            return;
        }
        var mappings = await dbContext.ModelComponentMappings
            .Where(mapping => models.Values.Select(entry => entry.Model.Id).Contains(mapping.Model3DId))
            .ToListAsync(cancellationToken);
        var reasonCodes = await dbContext.ReasonCodes.AsNoTracking().ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var number = 0;
        foreach (var seed in DefectSeeds)
        {
            var (model, markerPositions) = models[seed.ModelCode];
            if (!markerPositions.TryGetValue(seed.PartName, out var markerPosition))
            {
                continue;
            }
            number++;
            var defectCode = defectCodes[seed.DefectCode];
            var mapping = mappings.Where(entry => entry.Model3DId == model.Id && entry.PartName == seed.PartName).OrderBy(entry => entry.TargetKind).FirstOrDefault();
            var occurredAt = now.AddDays(-seed.DaysAgo);
            var reasonCode = reasonCodes.FirstOrDefault(entry => entry.Code == ReasonFor(seed.DefectCode));
            var data = new ModelDefectData(
                model.Id, seed.PartName, markerPosition, defectCode.Id, defectCode.Code, ReasonFor(seed.DefectCode), defectCode.DefaultSeverity,
                seed.Quantity, seed.Notes, occurredAt, mapping?.TargetKind, mapping?.TargetCode,
                null, seed.OrderNumber, null, seed.LotNumber, null, seed.SerialNumber, null);
            var defect = new ModelDefect($"{DefectNumberPrefix}{number:0000}", data, "demo.inspector");
            defect.AttachReasonCode(reasonCode?.Id);
            if (seed.Resolved)
            {
                defect.Resolve("Reworked and re-inspected (demo).", occurredAt.AddDays(1), "demo.inspector");
            }
            dbContext.ModelDefects.Add(defect);
        }
    }

    // ---- reading the sample files -------------------------------------------------------------------

    private static byte[] ReadSampleBytes(string fileName)
    {
        var assembly = typeof(DemoModelDefectSeeder).Assembly;
        using var stream = assembly.GetManifestResourceStream($"SampleModels.{fileName}")
            ?? throw new InvalidOperationException($"The sample model {fileName} is not embedded in the build.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>
    /// Reads the part names (nodes with a mesh) and, for each, a point on the top of its bounding box (from the
    /// position accessor limits). The sample files have no node transforms, so the box is in model units.
    /// </summary>
    internal static Dictionary<string, string> ReadMarkerPositions(byte[] glb, out List<string> partNames, out byte[] bytes)
    {
        bytes = glb;
        partNames = [];
        var positions = new Dictionary<string, string>();
        var jsonLength = BitConverter.ToInt32(glb, 12);
        using var document = JsonDocument.Parse(glb.AsMemory(20, jsonLength));
        var root = document.RootElement;
        var meshes = root.GetProperty("meshes");
        var accessors = root.GetProperty("accessors");
        foreach (var node in root.GetProperty("nodes").EnumerateArray())
        {
            if (!node.TryGetProperty("mesh", out var meshIndex) || !node.TryGetProperty("name", out var nameElement))
            {
                continue;
            }
            var partName = nameElement.GetString()!;
            partNames.Add(partName);
            var positionAccessor = meshes[meshIndex.GetInt32()].GetProperty("primitives")[0].GetProperty("attributes").GetProperty("POSITION").GetInt32();
            var accessor = accessors[positionAccessor];
            var minimum = accessor.GetProperty("min").EnumerateArray().Select(value => value.GetDouble()).ToArray();
            var maximum = accessor.GetProperty("max").EnumerateArray().Select(value => value.GetDouble()).ToArray();
            var centreX = (minimum[0] + maximum[0]) / 2;
            var centreZ = (minimum[2] + maximum[2]) / 2;
            positions[partName] = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{centreX:0.####},{maximum[1]:0.####},{centreZ:0.####}");
        }
        return positions;
    }
}
