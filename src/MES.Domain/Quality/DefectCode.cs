using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>
/// An entry of the defect catalog (for example "SCRATCH", "DIM-OOT", "SOLDER-BRIDGE"). Defect codes classify
/// failed inspections and nonconformances so that defects can be counted and ranked (Pareto analysis).
/// </summary>
public class DefectCode : TenantEntity
{
    private DefectCode() { }

    public DefectCode(string code, string name, string? category, DefectSeverity defaultSeverity, string? description)
    {
        Code = Guard.Code(code, "Defect code");
        Update(name, category, defaultSeverity, description);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    /// <summary>Free grouping such as "Surface", "Dimension", "Soldering", "Packaging".</summary>
    public string? Category { get; private set; }
    public DefectSeverity DefaultSeverity { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string? category, DefectSeverity defaultSeverity, string? description)
    {
        Name = Guard.Required(name, "Name");
        Category = Guard.Optional(category, "Category", 100);
        DefaultSeverity = defaultSeverity;
        Description = Guard.Optional(description, "Description", 1000);
    }

    public void SetActive(bool active)
    {
        IsActive = active;
    }
}
