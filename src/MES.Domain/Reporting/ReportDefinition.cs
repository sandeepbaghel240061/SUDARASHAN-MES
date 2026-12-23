using MES.Domain.Common;

namespace MES.Domain.Reporting;

/// <summary>
/// A saved report: which dataset it reads and the specification (columns, filters, sorting, grouping) as JSON.
/// A report never contains SQL. It can only choose from the fields that the dataset itself offers, so a report
/// cannot reach data the dataset does not expose.
/// </summary>
public class ReportDefinition : TenantEntity
{
    private ReportDefinition() { }

    public ReportDefinition(
        string code,
        string name,
        string? description,
        string datasetKey,
        string specificationJson,
        bool isShared,
        string owner)
    {
        Code = Guard.Code(code, "Report code");
        Owner = Guard.Required(owner, "Owner", 256);
        Update(name, description, datasetKey, specificationJson, isShared);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public string DatasetKey { get; private set; } = default!;

    /// <summary>The report specification as JSON (see ReportSpecification in MES.Reporting).</summary>
    public string SpecificationJson { get; private set; } = default!;

    /// <summary>A shared report is visible to everybody who may run reports; a private report only to its owner.</summary>
    public bool IsShared { get; private set; }

    public string Owner { get; private set; } = default!;

    public void Update(string name, string? description, string datasetKey, string specificationJson, bool isShared)
    {
        Name = Guard.Required(name, "Name", 200);
        Description = Guard.Optional(description, "Description", 1000);
        DatasetKey = Guard.Required(datasetKey, "Dataset", 50);
        SpecificationJson = Guard.Required(specificationJson, "Specification", 8000);
        IsShared = isShared;
    }
}
