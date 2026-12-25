using MES.Application.Abstractions;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using MES.Domain.ReasonCodes;
using MES.Shared.Help;
using Microsoft.EntityFrameworkCore;

namespace MES.ProcessEngine.Custom.Projects;

/// <summary>
/// The sample project of the Process Builder, installed with the demo data (Seed:DemoData, never in Production): the
/// Quality defect project, released and switched on, with a few DEMO- records, so it can be opened and tried at once.
/// Everything starts with DEMO-QD; the demo reset removes it. To make your own, copy it on the Projects page.
/// </summary>
internal sealed class ProjectDemoContributor : IDemoDataContributor
{
    private const string DesignerName = "demo-designer";
    private const string ReleaserName = "demo-release";

    public async Task SeedAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken)
    {
        await SeedProjectAsync(dbContext, "QUALITY-DEFECT", DemoDataSet.QualityDefectProjectCode, DemoDataSet.QualityDefectProjectName, cancellationToken);
        await SeedProjectAsync(dbContext, "ORDER-MANAGEMENT", DemoDataSet.OrderManagementProjectCode, DemoDataSet.OrderManagementProjectName, cancellationToken);
    }

    private static async Task SeedProjectAsync(IApplicationDbContext dbContext, string templateCode, string projectCode, string projectName, CancellationToken cancellationToken)
    {
        if (await dbContext.CustomDefinitions.AnyAsync(definition => definition.Kind == CustomKind.Project && definition.Code == projectCode, cancellationToken))
        {
            return;
        }
        var template = ProjectTemplates.Find(templateCode)!;
        var content = template.Build(projectCode);
        var now = DateTimeOffset.UtcNow;

        var tables = new Dictionary<string, CustomDefinition>();
        foreach (var table in content.Tables)
        {
            var definition = AddReleased(dbContext, CustomKind.Table, $"{projectCode}-{table.Suffix}", table.Name, table.Description, CustomJson.Write(table.Body), now);
            tables[definition.Code] = definition;
        }
        foreach (var function in content.Functions)
        {
            AddReleased(dbContext, CustomKind.Function, $"{projectCode}-{function.Suffix}", function.Name, function.Description, CustomJson.Write(function.Body), now);
        }
        foreach (var operation in content.Operations)
        {
            AddReleased(dbContext, CustomKind.Operation, $"{projectCode}-{operation.Suffix}", operation.Name, operation.Description, CustomJson.Write(operation.Body), now);
        }
        foreach (var form in content.Forms)
        {
            AddReleased(dbContext, CustomKind.Form, $"{projectCode}-{form.Suffix}", form.Name, form.Description, CustomJson.Write(form.Body), now);
        }
        foreach (var process in content.Processes)
        {
            var definition = new ProcessDefinition(
                $"{projectCode}-{process.Suffix}", process.Name, process.Description, "Demo", false, null, process.GraphJson, DesignerName);
            definition.Release(1, "Demo release", now, ReleaserName);
            dbContext.ProcessDefinitions.Add(definition);
        }
        var projectBody = content.ToProjectBody(projectCode, template.Code);
        AddReleased(dbContext, CustomKind.Project, projectCode, projectName, template.Description, CustomJson.Write(projectBody), now);
        dbContext.CustomProjectEnablements.Add(new CustomProjectEnablement(projectCode, null, ReleaserName));

        if (templateCode == "QUALITY-DEFECT")
        {
            await AddSampleRowsAsync(dbContext, projectCode, tables, cancellationToken);
        }
        else if (templateCode == "ORDER-MANAGEMENT")
        {
            AddSampleOrders(dbContext, projectCode, tables);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken)
    {
        var prefix = DemoDataSet.CodePrefix;
        var demoTableIds = await dbContext.CustomDefinitions.AsNoTracking()
            .Where(definition => definition.Kind == CustomKind.Table && definition.Code.StartsWith(prefix))
            .Select(definition => definition.Id)
            .ToListAsync(cancellationToken);
        await dbContext.CustomTableRows.Where(row => demoTableIds.Contains(row.CustomTableId)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.CustomProjectEnablements.Where(enablement => enablement.ProjectCode.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken);
        await dbContext.CustomDefinitions.Where(definition => definition.Code.StartsWith(prefix)).ExecuteDeleteAsync(cancellationToken);
    }

    private static CustomDefinition AddReleased(
        IApplicationDbContext dbContext,
        CustomKind kind,
        string code,
        string name,
        string description,
        string bodyJson,
        DateTimeOffset now)
    {
        var definition = new CustomDefinition(kind, code, name, description, CustomValidation.Normalize(kind, bodyJson), DesignerName);
        definition.Publish(ReleaserName, now);
        dbContext.CustomDefinitions.Add(definition);
        return definition;
    }

    /// <summary>Six sample orders in different states, so the list and the overview have something to show.</summary>
    private static void AddSampleOrders(IApplicationDbContext dbContext, string projectCode, Dictionary<string, CustomDefinition> tables)
    {
        var orders = tables[$"{projectCode}-ORDERS"];
        var events = tables[$"{projectCode}-EVENTS"];
        var samples = new (string No, string Customer, decimal Quantity, decimal Price, string Priority, string Status)[]
        {
            ("DEMO-SO-1001", "Apex Motors Pvt Ltd (demo)", 20, 450, "Normal", "Open"),
            ("DEMO-SO-1002", "Apex Motors Pvt Ltd (demo)", 5, 980, "Urgent", "Open"),
            ("DEMO-SO-1003", "Bharat Hydraulics (demo)", 100, 120, "Normal", "Confirmed"),
            ("DEMO-SO-1004", "Bharat Hydraulics (demo)", 12, 300, "Normal", "Approved"),
            ("DEMO-SO-1005", "Kaveri Engineering (demo)", 40, 75, "Normal", "Rejected"),
            ("DEMO-SO-1006", "Kaveri Engineering (demo)", 8, 1500, "Urgent", "Created"),
        };
        foreach (var sample in samples)
        {
            dbContext.CustomTableRows.Add(new CustomTableRow(orders.Id, ProcessVariables.ToJson(new Dictionary<string, object?>
            {
                ["orderNo"] = sample.No,
                ["customer"] = sample.Customer,
                ["productCode"] = DemoDataSet.PumpProductCode,
                ["quantity"] = sample.Quantity,
                ["unitPrice"] = sample.Price,
                ["valueTotal"] = sample.Quantity * sample.Price,
                ["priority"] = sample.Priority,
                ["status"] = sample.Status,
            })));
            dbContext.CustomTableRows.Add(new CustomTableRow(events.Id, ProcessVariables.ToJson(new Dictionary<string, object?>
            {
                ["orderNo"] = sample.No,
                ["event"] = $"Order is {sample.Status}",
            })));
        }
    }

    /// <summary>Six sample defects (codes from the shared reason catalog, when it has defect codes) and the decisions on three of them.</summary>
    private static async Task AddSampleRowsAsync(
        IApplicationDbContext dbContext,
        string projectCode,
        Dictionary<string, CustomDefinition> tables,
        CancellationToken cancellationToken)
    {
        var defectCodes = await dbContext.ReasonCodes.AsNoTracking()
            .Where(reasonCode => reasonCode.IsActive && reasonCode.Category == ReasonCategory.Defect)
            .OrderBy(reasonCode => reasonCode.Code)
            .Select(reasonCode => reasonCode.Code)
            .Take(3)
            .ToListAsync(cancellationToken);
        if (defectCodes.Count == 0)
        {
            return;
        }
        var defectsTable = tables[$"{projectCode}-DEFECTS"];
        var dispositionsTable = tables[$"{projectCode}-DISPOSITIONS"];
        var samples = new (string Part, string Serial, int CodeIndex, decimal Quantity, string Severity, string? Disposition)[]
        {
            ("DEMO-FG-PUMP", "SN-1001", 0, 2, "Minor", "REWORK"),
            ("DEMO-FG-PUMP", "SN-1002", 0, 1, "Major", "SCRAP"),
            ("DEMO-FG-PUMP", "SN-1003", 1, 3, "Minor", "REPAIR"),
            ("DEMO-CMP-SEAL", "SN-2001", 1, 1, "Minor", null),
            ("DEMO-CMP-SEAL", "SN-2002", 2, 4, "Critical", null),
            ("DEMO-FG-PUMP", "SN-1004", 0, 1, "Minor", null),
        };
        var number = 0;
        foreach (var sample in samples)
        {
            number++;
            var defectNo = $"{projectCode}-{number:0000}";
            var code = defectCodes[Math.Min(sample.CodeIndex, defectCodes.Count - 1)];
            dbContext.CustomTableRows.Add(new CustomTableRow(defectsTable.Id, ProcessVariables.ToJson(new Dictionary<string, object?>
            {
                ["defectNo"] = defectNo,
                ["reasonCode"] = code,
                ["partNumber"] = sample.Part,
                ["serialNumber"] = sample.Serial,
                ["quantity"] = sample.Quantity,
                ["severity"] = sample.Severity,
                ["status"] = sample.Disposition is null ? "Open" : "Dispositioned",
                ["disposition"] = sample.Disposition,
            })));
            if (sample.Disposition is not null)
            {
                dbContext.CustomTableRows.Add(new CustomTableRow(dispositionsTable.Id, ProcessVariables.ToJson(new Dictionary<string, object?>
                {
                    ["defectNo"] = defectNo,
                    ["disposition"] = sample.Disposition,
                    ["partNumber"] = sample.Part,
                    ["serialNumber"] = sample.Serial,
                    ["quantity"] = sample.Quantity,
                })));
            }
        }
    }
}
