namespace MES.OpcSimulator;

/// <summary>The data types the simulator exposes. They map to the MES tag data types.</summary>
public enum SimulatedDataType
{
    Boolean,
    Int32,
    UInt32,
    Double,
    String,
}

/// <summary>One tag of the simulated machine: where it lives in the address space and how a client may use it.</summary>
/// <param name="Group">Folder under the machine node, for example Counters.</param>
/// <param name="Name">Tag name, unique inside its group.</param>
/// <param name="DataType">The OPC UA data type of the value.</param>
/// <param name="IsWritable">True when a client (for example the Machine Integrator) may write the tag.</param>
/// <param name="InitialValue">Value at start-up.</param>
/// <param name="Description">What the tag means, shown as the node description.</param>
public sealed record SimulatedTag(
    string Group,
    string Name,
    SimulatedDataType DataType,
    bool IsWritable,
    object InitialValue,
    string Description)
{
    /// <summary>Name used for the OPC UA node id and inside the simulation, for example Counters.GoodCount.</summary>
    public string FullName => $"{Group}.{Name}";
}
