namespace MES.Domain.ModelDefects;

/// <summary>What a part of a 3D model stands for in the MES. The target is identified by its business code.</summary>
public enum ComponentTargetKind
{
    /// <summary>A material that is a component in a bill of materials (target code = material code).</summary>
    BomComponent = 1,

    /// <summary>A routing operation (target code = ROUTINGCODE/OPERATIONNUMBER, for example RT-1/10).</summary>
    Operation = 2,

    /// <summary>A machine or a part of a machine (target code = machine code).</summary>
    MachinePart = 3,

    /// <summary>A tool, fixture or gauge (target code = tool code).</summary>
    Tool = 4,

    /// <summary>The finished product the part belongs to (target code = product code).</summary>
    Product = 5,
}

/// <summary>How a mapping between a model part and an MES item came about.</summary>
public enum ComponentMappingSource
{
    /// <summary>Entered by a person.</summary>
    Manual = 1,

    /// <summary>Proposed by the name matcher and accepted by a person.</summary>
    AcceptedSuggestion = 2,
}

/// <summary>Life cycle of a defect recorded on a model part.</summary>
public enum ModelDefectStatus
{
    /// <summary>Found and not yet dealt with.</summary>
    Open = 1,

    /// <summary>Dealt with (reworked, scrapped or accepted); the comment says how.</summary>
    Resolved = 2,

    /// <summary>Recorded by mistake.</summary>
    Cancelled = 3,
}
