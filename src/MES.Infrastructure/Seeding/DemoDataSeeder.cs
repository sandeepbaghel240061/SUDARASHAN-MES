using MES.Domain.Deployment;
using MES.Domain.MasterData;
using MES.Application.Abstractions;
using MES.Domain.Models3D;
using MES.Domain.ReasonCodes;
using MES.Domain.Organization;
using MES.Domain.ProcessEngine;
using MES.Infrastructure.Persistence;
using MES.Shared.Help;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MES.Infrastructure.Seeding;

/// <summary>
/// Creates and removes the demo master data that the help examples use (see <see cref="DemoDataSet"/>). It only ever
/// touches records whose code starts with <see cref="DemoDataSet.CodePrefix"/>, so real data is never changed.
/// It is called by the database initializer only when demo data is switched on and the environment is not Production.
/// </summary>
public sealed class DemoDataSeeder(ILogger<DemoDataSeeder> logger)
{
    /// <summary>Adds each demo record that does not exist yet. Safe to run repeatedly.</summary>
    public async Task SeedAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        var pieceUnit = await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(unit => unit.Code == "PC", cancellationToken);
        var kilogramUnit = await dbContext.UnitsOfMeasure.FirstOrDefaultAsync(unit => unit.Code == "KG", cancellationToken);
        if (pieceUnit is null || kilogramUnit is null)
        {
            logger.LogWarning("Demo data skipped: units PC and KG are missing.");
            return;
        }

        var family = await dbContext.ProductFamilies
            .FirstOrDefaultAsync(existing => existing.Code == DemoDataSet.ProductFamilyCode, cancellationToken);
        if (family is null)
        {
            family = new ProductFamily(
                DemoDataSet.ProductFamilyCode,
                DemoDataSet.ProductFamilyName,
                "Demo family for the help examples",
                IndustryType.Automotive);
            dbContext.ProductFamilies.Add(family);
        }

        await AddMaterialIfMissingAsync(
            dbContext,
            DemoDataSet.SteelBarMaterialCode,
            DemoDataSet.SteelBarMaterialName,
            MaterialType.RawMaterial,
            kilogramUnit.Id,
            family.Id,
            isLotControlled: true,
            isSerialControlled: false,
            cancellationToken);
        await AddMaterialIfMissingAsync(
            dbContext,
            DemoDataSet.SealMaterialCode,
            DemoDataSet.SealMaterialName,
            MaterialType.Component,
            pieceUnit.Id,
            family.Id,
            isLotControlled: true,
            isSerialControlled: false,
            cancellationToken);
        var pumpMaterial = await AddMaterialIfMissingAsync(
            dbContext,
            DemoDataSet.PumpMaterialCode,
            DemoDataSet.PumpMaterialName,
            MaterialType.FinishedGood,
            pieceUnit.Id,
            family.Id,
            isLotControlled: true,
            isSerialControlled: true,
            cancellationToken);

        var pumpProductExists = await dbContext.Products
            .AnyAsync(existing => existing.Code == DemoDataSet.PumpProductCode, cancellationToken);
        if (!pumpProductExists)
        {
            dbContext.Products.Add(new Product(
                DemoDataSet.PumpProductCode,
                DemoDataSet.PumpProductName,
                "Demo product for the help examples",
                family.Id,
                pieceUnit.Id,
                pumpMaterial.Id,
                IndustryType.Automotive));
        }

        if (!await dbContext.Suppliers.AnyAsync(existing => existing.Code == DemoDataSet.SupplierCode, cancellationToken))
        {
            var supplier = new Supplier(
                DemoDataSet.SupplierCode,
                DemoDataSet.SupplierName,
                "Meera Shah",
                "sales@precision-steels.example",
                "+91 20 5550 0101",
                "IN",
                null);
            supplier.SetApprovalStatus(SupplierApprovalStatus.Approved);
            dbContext.Suppliers.Add(supplier);
        }

        if (!await dbContext.Customers.AnyAsync(existing => existing.Code == DemoDataSet.CustomerCode, cancellationToken))
        {
            dbContext.Customers.Add(new Customer(
                DemoDataSet.CustomerCode,
                DemoDataSet.CustomerName,
                "Vikram Rao",
                "purchasing@apex-motors.example",
                "+91 22 5550 0202",
                "IN",
                null));
        }

        await AddOperatorIfMissingAsync(dbContext, DemoDataSet.FirstOperatorNumber, "Asha", "Patil", "DEMO-B01", cancellationToken);
        await AddOperatorIfMissingAsync(dbContext, DemoDataSet.SecondOperatorNumber, "Ravi", "Kulkarni", "DEMO-B02", cancellationToken);

        await AddDemoModelIfMissingAsync(dbContext, cancellationToken);
        await AddDemoReasonCodesIfMissingAsync(dbContext, cancellationToken);
        await AddDeploymentDemoIfMissingAsync(dbContext, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await DemoModelDefectSeeder.SeedAsync(dbContext, cancellationToken);
        logger.LogInformation("Demo data is in place (records with codes starting {Prefix}).", DemoDataSet.CodePrefix);
    }

    /// <summary>
    /// Removes the demo records. A record that real data already refers to is left in place and logged, so
    /// resetting can never damage production data.
    /// </summary>
    public async Task ResetAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        var prefix = DemoDataSet.CodePrefix;
        await TryDeleteAsync("products", () => dbContext.Products
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("materials", () => dbContext.Materials
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("product families", () => dbContext.ProductFamilies
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("suppliers", () => dbContext.Suppliers
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("customers", () => dbContext.Customers
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("3D model defects", () => dbContext.ModelDefects
            .Where(record => record.Number.StartsWith(DemoModelDefectSeeder.DefectNumberPrefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("3D models", () => dbContext.Models3D
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("demo defect types", () => dbContext.DefectCodes
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("sample reason events", () => dbContext.ReasonCodeUsages
            .Where(record => record.SourceType == DemoDataSet.ReasonEventSourceType).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("deployment projects", () => dbContext.DeploymentProjects
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("hub services", () => dbContext.ManagedServices
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("deployment environments", () => dbContext.DeploymentEnvironments
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("business rules", () => dbContext.BusinessRules
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("processes", () => dbContext.ProcessDefinitions
            .Where(record => record.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
        await TryDeleteAsync("operators", () => dbContext.Operators
            .Where(record => record.EmployeeNumber.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken));
    }

    /// <summary>
    /// The starter reason catalog (when the catalog is empty) and about 40 sample events of the last month, so the
    /// Pareto analysis has something to show. The events carry the source type "DemoData"; the reset removes them.
    /// </summary>
    private static async Task AddDemoReasonCodesIfMissingAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.ReasonCodeUsages.AnyAsync(usage => usage.SourceType == DemoDataSet.ReasonEventSourceType, cancellationToken))
        {
            return;
        }
        await ReasonCodeSeeding.AddMissingDefaultsAsync(dbContext, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var catalog = await dbContext.ReasonCodes.ToListAsync(cancellationToken);
        var codesById = catalog.ToDictionary(reasonCode => reasonCode.Id);
        // Sample events: code, how many times, scrap quantity or minutes each time.
        var sample = new (string Code, ReasonContext Context, int Times, decimal Quantity, decimal Minutes)[]
        {
            ("SCRAP-DIMENSION", ReasonContext.ScrapReport, 9, 6, 0),
            ("SCRAP-SURFACE", ReasonContext.ScrapReport, 7, 3, 0),
            ("SCRAP-SETUP", ReasonContext.ScrapReport, 4, 4, 0),
            ("SCRAP-TOOL", ReasonContext.ScrapReport, 2, 8, 0),
            ("REWORK-SURFACE", ReasonContext.ReworkReport, 3, 5, 0),
            ("DT-BREAKDOWN", ReasonContext.MachineDowntime, 3, 0, 95),
            ("DT-TOOLCHANGE", ReasonContext.MachineDowntime, 6, 0, 18),
            ("DT-NO-MATERIAL", ReasonContext.MachineDowntime, 4, 0, 32),
            ("HOLD-MATERIAL", ReasonContext.OrderHold, 2, 0, 0),
            ("HOLD-QUALITY", ReasonContext.OrderHold, 1, 0, 0),
            ("MAT-SUPPLIER-DEFECT", ReasonContext.LotStatusChange, 2, 0, 0),
            ("MAINT-WAIT-PARTS", ReasonContext.MaintenanceHold, 2, 0, 0),
        };
        var now = DateTimeOffset.UtcNow;
        var counter = 0;
        foreach (var (code, context, times, quantity, minutes) in sample)
        {
            var reasonCode = catalog.FirstOrDefault(existing => existing.Code == code);
            if (reasonCode is null)
            {
                continue;
            }
            var parentCode = reasonCode.ParentId is { } parentId && codesById.TryGetValue(parentId, out var parent) ? parent.Code : null;
            for (var occurrence = 0; occurrence < times; occurrence++)
            {
                counter++;
                var usage = new ReasonCodeUsage(reasonCode, context, now.AddHours(-(counter * 17 % 700) - 1), "demo");
                usage.SetParentCode(parentCode);
                usage.SetEventFacts(new ReasonEventFacts(
                    Quantity: quantity > 0 ? quantity : null,
                    Minutes: minutes > 0 ? minutes + occurrence * 4 : null,
                    SourceType: DemoDataSet.ReasonEventSourceType));
                dbContext.ReasonCodeUsages.Add(usage);
            }
        }
    }

    /// <summary>A generated pump (see <see cref="DemoModelFactory"/>) with four work instruction steps.</summary>
    private static async Task AddDemoModelIfMissingAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        var modelExists = await dbContext.Models3D.AnyAsync(existing => existing.Code == DemoDataSet.PumpModelCode, cancellationToken);
        if (modelExists)
        {
            return;
        }

        var fileBytes = DemoModelFactory.CreatePumpGlb();
        var model = new Model3D(
            DemoDataSet.PumpModelCode,
            DemoDataSet.PumpModelName,
            "Generated demonstration model: housing, cover, shaft, flange and four bolts.",
            "A",
            "demo-pump.glb",
            fileBytes.LongLength,
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(fileBytes)).ToLowerInvariant(),
            DemoModelFactory.PartNames);
        dbContext.Models3D.Add(model);
        dbContext.Model3DContents.Add(new Model3DContent(model.Id, fileBytes));
        dbContext.Model3DLinks.Add(model.Link(Model3DTargetKind.Product, DemoDataSet.PumpProductCode));
        dbContext.Model3DLinks.Add(model.Link(Model3DTargetKind.Machine, DemoDataSet.SampleMachineCode));

        var steps = new[]
        {
            model.AddAnnotation(1, "Place the housing", "Put the housing on the fixture with the port facing you.",
                "0,1,0", DemoModelFactory.HousingPartName, "3.5,2.8,3.5", "0,0.6,0"),
            model.AddAnnotation(2, "Insert the shaft", "Push the shaft through the housing until it touches the stop.",
                "0.4,0.5,0.7", DemoModelFactory.ShaftPartName, "2,1,3.8", "0.4,0.5,0"),
            model.AddAnnotation(3, "Fit the flange", "Slide the flange over the shaft end and align the marks.",
                "-1.06,0.5,0.5", DemoModelFactory.FlangePartName, "-4,1.5,2.5", "-1,0.5,0"),
            model.AddAnnotation(4, "Fit the cover and tighten the bolts", "Fit the cover and tighten the four bolts to 25 Nm, crosswise.",
                "-0.8,1.4,-0.45", DemoModelFactory.CoverPartName, "-1,3.4,2.2", "0,1,0"),
        };
        foreach (var step in steps)
        {
            dbContext.Model3DAnnotations.Add(step);
        }
    }

    /// <summary>
    /// For the Global Process Manager help: two released processes, two active rules (one starts the deviation
    /// process), a project that lists them, and two other environments to send packages to.
    /// </summary>
    private static async Task AddDeploymentDemoIfMissingAsync(MesDbContext dbContext, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        const string designerName = "demo-designer";
        const string releaserName = "demo-release";

        foreach (var (processCode, processName) in new[]
        {
            (DemoDataSet.LineClearanceProcessCode, "Line clearance before start (demo)"),
            (DemoDataSet.DeviationProcessCode, "Deviation handling (demo)"),
        })
        {
            if (await dbContext.ProcessDefinitions.AnyAsync(existing => existing.Code == processCode, cancellationToken))
            {
                continue;
            }
            var process = new ProcessDefinition(
                processCode, processName, "Demo process for the Global Process Manager help", "Demo", false, null,
                ProcessGraph.Empty().ToJson(), designerName);
            process.Release(1, "Demo release", now, releaserName);
            dbContext.ProcessDefinitions.Add(process);
        }

        await AddDemoRuleIfMissingAsync(
            dbContext,
            DemoDataSet.BlockNokRuleCode,
            new BusinessRuleData(
                "Block completion when the machine is not OK (demo)", "Demo rule", "production.operation.complete",
                "machine.status = \"Down\"", RuleAction.Block, "The machine is down; the operation cannot be completed.",
                null, null, 10, null),
            releaserName,
            now,
            cancellationToken);
        await AddDemoRuleIfMissingAsync(
            dbContext,
            DemoDataSet.StartDeviationRuleCode,
            new BusinessRuleData(
                "Start the deviation process on a quality stop (demo)", "Demo rule that starts a process", "production.operation.complete",
                "machine.status = \"Offline\"", RuleAction.StartProcess, "A deviation was started.",
                DemoDataSet.DeviationProcessCode, null, 20, null),
            releaserName,
            now,
            cancellationToken);

        if (!await dbContext.DeploymentProjects.AnyAsync(existing => existing.Code == DemoDataSet.DeploymentProjectCode, cancellationToken))
        {
            var project = new DeploymentProject(
                DemoDataSet.DeploymentProjectCode, DemoDataSet.DeploymentProjectName, "Processes and rules of line 3",
                "Demo/Assembly", "MAIN", isImported: false);
            project.AddItem(DeploymentItemKind.ProcessDefinition, DemoDataSet.LineClearanceProcessCode, "Line clearance before start (demo)", isAutomaticDependency: false);
            project.AddItem(DeploymentItemKind.BusinessRule, DemoDataSet.BlockNokRuleCode, "Block completion when the machine is not OK (demo)", isAutomaticDependency: false);
            dbContext.DeploymentProjects.Add(project);
        }

        if (!await dbContext.DeploymentEnvironments.AnyAsync(existing => existing.Code == DemoDataSet.TestEnvironmentCode, cancellationToken))
        {
            dbContext.DeploymentEnvironments.Add(new DeploymentEnvironment(
                DemoDataSet.TestEnvironmentCode, "Test system (demo)", EnvironmentKind.Test, "Pune test", "India",
                "https://mes-test.example.test", "demo-test-token", isLocal: false, isPrimary: false, requiresApproval: false));
        }
        if (!await dbContext.DeploymentEnvironments.AnyAsync(existing => existing.Code == DemoDataSet.PlantBEnvironmentCode, cancellationToken))
        {
            dbContext.DeploymentEnvironments.Add(new DeploymentEnvironment(
                DemoDataSet.PlantBEnvironmentCode, "Plant B production (demo)", EnvironmentKind.Production, "Plant B", "Germany",
                "https://mes-plant-b.example.test", "demo-plant-b-token", isLocal: false, isPrimary: false, requiresApproval: true));
        }

        // The services of this installation (they answer when the apps run on their usual ports) and one remote API.
        await AddDemoServiceIfMissingAsync(dbContext, DemoDataSet.ApiServiceCode, "MES API (this system)", ServiceKind.MesApi, "http://localhost:5101", null, acceptsPackages: true, cancellationToken);
        await AddDemoServiceIfMissingAsync(dbContext, DemoDataSet.PortalServiceCode, "Portal (this system)", ServiceKind.Portal, "http://localhost:5100", null, acceptsPackages: false, cancellationToken);
        await AddDemoServiceIfMissingAsync(dbContext, DemoDataSet.ProcessBuilderServiceCode, "Process Builder (this system)", ServiceKind.ProcessBuilder, "http://localhost:5102", "/", acceptsPackages: false, cancellationToken);
        await AddDemoServiceIfMissingAsync(dbContext, DemoDataSet.PlantBApiServiceCode, "MES API of plant B (demo)", ServiceKind.MesApi, "https://mes-plant-b.example.test", null, acceptsPackages: true, cancellationToken, DemoDataSet.PlantBEnvironmentCode);
    }

    private static async Task AddDemoServiceIfMissingAsync(
        MesDbContext dbContext,
        string serviceCode,
        string serviceName,
        ServiceKind kind,
        string baseAddress,
        string? healthPath,
        bool acceptsPackages,
        CancellationToken cancellationToken,
        string? environmentCode = null)
    {
        if (await dbContext.ManagedServices.AnyAsync(existing => existing.Code == serviceCode, cancellationToken))
        {
            return;
        }
        Guid? environmentId = null;
        if (environmentCode is not null)
        {
            environmentId = await dbContext.DeploymentEnvironments
                .Where(environment => environment.Code == environmentCode)
                .Select(environment => (Guid?)environment.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
        dbContext.ManagedServices.Add(new ManagedService(serviceCode, serviceName, kind, baseAddress, healthPath, environmentId, null, acceptsPackages));
    }

    private static async Task AddDemoRuleIfMissingAsync(
        MesDbContext dbContext,
        string ruleCode,
        BusinessRuleData ruleData,
        string activatorName,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (await dbContext.BusinessRules.AnyAsync(existing => existing.Code == ruleCode, cancellationToken))
        {
            return;
        }
        var rule = new BusinessRule(ruleCode, ruleData, "demo-designer");
        rule.Activate(now, activatorName);
        dbContext.BusinessRules.Add(rule);
    }

    private async Task TryDeleteAsync(string kindOfRecord, Func<Task<int>> deleteAction)
    {
        try
        {
            var deletedCount = await deleteAction();
            logger.LogInformation("Demo data reset: removed {Count} {Kind}.", deletedCount, kindOfRecord);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(
                exception,
                "Demo data reset: some demo {Kind} are used by other records and were kept.",
                kindOfRecord);
        }
    }

    private static async Task<Material> AddMaterialIfMissingAsync(
        MesDbContext dbContext,
        string code,
        string name,
        MaterialType type,
        Guid baseUnitId,
        Guid productFamilyId,
        bool isLotControlled,
        bool isSerialControlled,
        CancellationToken cancellationToken)
    {
        var existingMaterial = await dbContext.Materials
            .FirstOrDefaultAsync(material => material.Code == code, cancellationToken);
        if (existingMaterial is not null)
        {
            return existingMaterial;
        }
        var material = new Material(
            code,
            name,
            "Demo material for the help examples",
            type,
            baseUnitId,
            productFamilyId,
            isLotControlled,
            isSerialControlled,
            null,
            null);
        material.ChangeStatus(MaterialStatus.Active);
        dbContext.Materials.Add(material);
        return material;
    }

    private static async Task AddOperatorIfMissingAsync(
        MesDbContext dbContext,
        string employeeNumber,
        string firstName,
        string lastName,
        string badgeId,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Operators
            .AnyAsync(existing => existing.EmployeeNumber == employeeNumber, cancellationToken);
        if (exists)
        {
            return;
        }
        var plantId = await dbContext.Plants
            .Where(plant => plant.Code == DemoDataSet.SamplePlantCode)
            .Select(plant => (Guid?)plant.Id)
            .FirstOrDefaultAsync(cancellationToken);
        dbContext.Operators.Add(new Operator(employeeNumber, firstName, lastName, plantId, badgeId, null));
    }
}
