using MES.Domain.Common;

namespace MES.Domain.ModelDefects;

/// <summary>
/// Says that one named part of a 3D model is a real item of the MES: a BOM component, an operation, a machine part,
/// a tool or the product. One part can be mapped to several items (for example a bolt that is a BOM component and
/// is fitted in one operation), but only once per kind of item.
/// </summary>
public class ModelComponentMapping : TenantEntity
{
    private ModelComponentMapping() { }

    public ModelComponentMapping(
        Guid model3DId,
        string partName,
        ComponentTargetKind targetKind,
        string targetCode,
        string? targetName,
        ComponentMappingSource source,
        string? notes)
    {
        Model3DId = model3DId;
        PartName = Guard.Required(partName, "Part name", 200);
        TargetKind = targetKind;
        TargetCode = Guard.Code(targetCode, "Target code");
        TargetName = Guard.Optional(targetName, "Target name", 200);
        Source = source;
        Notes = Guard.Optional(notes, "Notes", 500);
    }

    public Guid Model3DId { get; private set; }

    /// <summary>The name of the part in the model file.</summary>
    public string PartName { get; private set; } = default!;

    public ComponentTargetKind TargetKind { get; private set; }

    public string TargetCode { get; private set; } = default!;

    /// <summary>The name of the target when the mapping was made, to show without looking it up.</summary>
    public string? TargetName { get; private set; }

    public ComponentMappingSource Source { get; private set; }

    public string? Notes { get; private set; }

    public void ChangeTarget(string targetCode, string? targetName, string? notes)
    {
        TargetCode = Guard.Code(targetCode, "Target code");
        TargetName = Guard.Optional(targetName, "Target name", 200);
        Notes = Guard.Optional(notes, "Notes", 500);
        Source = ComponentMappingSource.Manual;
    }
}
