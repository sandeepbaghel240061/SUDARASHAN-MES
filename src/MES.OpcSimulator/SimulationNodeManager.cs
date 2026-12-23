using Opc.Ua;
using Opc.Ua.Server;

namespace MES.OpcSimulator;

/// <summary>
/// The OPC UA address space of the simulator: Objects / Line1 / Press1 / {Group} / {Tag}. Values come from a
/// <see cref="MachineSimulation"/>; a client write to a writable tag is handed to the simulation, which may refuse it.
/// </summary>
public sealed class SimulationNodeManager : CustomNodeManager2
{
    private readonly MachineSimulation _simulation;
    private readonly Dictionary<string, BaseDataVariableState> _variablesByName = new(StringComparer.OrdinalIgnoreCase);

    public SimulationNodeManager(IServerInternal server, ApplicationConfiguration configuration, MachineSimulation simulation)
        : base(server, configuration, SimulatedTagCatalog.NamespaceUri)
    {
        _simulation = simulation;
        SystemContext.NodeIdFactory = this;
        _simulation.ValueChanged += OnSimulationValueChanged;
    }

    public override void CreateAddressSpace(IDictionary<NodeId, IList<IReference>> externalReferences)
    {
        lock (Lock)
        {
            if (!externalReferences.TryGetValue(ObjectIds.ObjectsFolder, out var objectsReferences))
            {
                objectsReferences = new List<IReference>();
                externalReferences[ObjectIds.ObjectsFolder] = objectsReferences;
            }

            var lineFolder = CreateFolder(null, SimulatedTagCatalog.LineName, SimulatedTagCatalog.LineName);
            lineFolder.AddReference(ReferenceTypes.Organizes, true, ObjectIds.ObjectsFolder);
            objectsReferences.Add(new NodeStateReference(ReferenceTypes.Organizes, false, lineFolder.NodeId));

            var machineFolder = CreateFolder(
                lineFolder,
                SimulatedTagCatalog.MachineName,
                $"{SimulatedTagCatalog.LineName}.{SimulatedTagCatalog.MachineName}");

            var groupFolders = new Dictionary<string, FolderState>(StringComparer.OrdinalIgnoreCase);
            foreach (var tag in SimulatedTagCatalog.All)
            {
                if (!groupFolders.TryGetValue(tag.Group, out var groupFolder))
                {
                    groupFolder = CreateFolder(
                        machineFolder,
                        tag.Group,
                        $"{SimulatedTagCatalog.LineName}.{SimulatedTagCatalog.MachineName}.{tag.Group}");
                    groupFolders[tag.Group] = groupFolder;
                }
                CreateVariable(groupFolder, tag);
            }

            AddPredefinedNode(SystemContext, lineFolder);
        }
    }

    /// <summary>Sets a value from inside the server, for example when the simulation moved on.</summary>
    private void OnSimulationValueChanged(string fullName, object value)
    {
        lock (Lock)
        {
            if (!_variablesByName.TryGetValue(fullName, out var variable))
            {
                return;
            }
            variable.Value = value;
            variable.StatusCode = StatusCodes.Good;
            variable.Timestamp = DateTime.UtcNow;
            variable.ClearChangeMasks(SystemContext, false);
        }
    }

    private FolderState CreateFolder(NodeState? parent, string name, string nodeIdText)
    {
        var folder = new FolderState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypes.Organizes,
            TypeDefinitionId = ObjectTypeIds.FolderType,
            NodeId = new NodeId(nodeIdText, NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = new LocalizedText("en", name),
            WriteMask = AttributeWriteMask.None,
            UserWriteMask = AttributeWriteMask.None,
            EventNotifier = EventNotifiers.None,
        };
        parent?.AddChild(folder);
        return folder;
    }

    private void CreateVariable(FolderState groupFolder, SimulatedTag tag)
    {
        var accessLevel = tag.IsWritable ? AccessLevels.CurrentReadOrWrite : AccessLevels.CurrentRead;
        var variable = new BaseDataVariableState(groupFolder)
        {
            SymbolicName = tag.Name,
            ReferenceTypeId = ReferenceTypes.Organizes,
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            NodeId = new NodeId(
                $"{SimulatedTagCatalog.LineName}.{SimulatedTagCatalog.MachineName}.{tag.FullName}",
                NamespaceIndex),
            BrowseName = new QualifiedName(tag.Name, NamespaceIndex),
            DisplayName = new LocalizedText("en", tag.Name),
            Description = new LocalizedText("en", tag.Description),
            DataType = ToDataTypeId(tag.DataType),
            ValueRank = ValueRanks.Scalar,
            AccessLevel = accessLevel,
            UserAccessLevel = accessLevel,
            Historizing = false,
            Value = _simulation.Get(tag.FullName),
            StatusCode = StatusCodes.Good,
            Timestamp = DateTime.UtcNow,
        };
        var tagFullName = tag.FullName;
        variable.OnSimpleWriteValue = (ISystemContext context, NodeState node, ref object value) =>
        {
            return HandleClientWrite(tagFullName, ref value);
        };
        groupFolder.AddChild(variable);
        _variablesByName[tag.FullName] = variable;
    }

    private ServiceResult HandleClientWrite(string fullName, ref object value)
    {
        try
        {
            // The simulation converts, stores and reacts (command handshakes). It publishes the new value to the node.
            _simulation.Write(fullName, value);
            value = _simulation.Get(fullName);
            return ServiceResult.Good;
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            return StatusCodes.BadTypeMismatch;
        }
    }

    private static NodeId ToDataTypeId(SimulatedDataType dataType)
    {
        switch (dataType)
        {
            case SimulatedDataType.Boolean:
                return DataTypeIds.Boolean;
            case SimulatedDataType.Int32:
                return DataTypeIds.Int32;
            case SimulatedDataType.UInt32:
                return DataTypeIds.UInt32;
            case SimulatedDataType.Double:
                return DataTypeIds.Double;
            default:
                return DataTypeIds.String;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _simulation.ValueChanged -= OnSimulationValueChanged;
        }
        base.Dispose(disposing);
    }
}
