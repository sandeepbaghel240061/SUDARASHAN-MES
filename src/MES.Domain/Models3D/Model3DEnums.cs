namespace MES.Domain.Models3D;

/// <summary>File format of a stored 3D model. Only the binary glTF format is accepted; CAD files such as STEP or
/// CATIA must be converted to GLB outside the system first.</summary>
public enum Model3DFormat
{
    Glb = 1,
}

/// <summary>What a 3D model is shown with. The target is identified by its business code.</summary>
public enum Model3DTargetKind
{
    Product = 1,
    Routing = 2,
    Operation = 3,
    Machine = 4,
    Tool = 5,
}
