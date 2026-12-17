using System.Globalization;
using MES.Domain.Common;

namespace MES.Domain.Machines;

public enum ModbusTable
{
    /// <summary>Read/write single bits (function codes 1, 5, 15).</summary>
    Coil = 1,
    /// <summary>Read-only single bits (function code 2).</summary>
    DiscreteInput = 2,
    /// <summary>Read/write 16-bit registers (function codes 3, 6, 16).</summary>
    HoldingRegister = 3,
    /// <summary>Read-only 16-bit registers (function code 4).</summary>
    InputRegister = 4,
}

/// <summary>A parsed Modbus tag address: table and zero-based offset.</summary>
public sealed record ModbusAddress(ModbusTable Table, ushort Offset)
{
    public bool IsBitTable => Table is ModbusTable.Coil or ModbusTable.DiscreteInput;
    public bool IsWritable => Table is ModbusTable.Coil or ModbusTable.HoldingRegister;

    /// <summary>Number of 16-bit registers a value of the given type occupies.</summary>
    public static int RegisterCount(TagDataType dataType)
    {
        switch (dataType)
        {
            case TagDataType.Boolean:
            case TagDataType.Int16:
            case TagDataType.UInt16:
                return 1;
            case TagDataType.Int32:
            case TagDataType.UInt32:
            case TagDataType.Float32:
                return 2;
            case TagDataType.Int64:
            case TagDataType.Float64:
                return 4;
            default:
                throw new DomainException($"Data type {dataType} is not supported for Modbus registers.");
        }
    }

    /// <summary>Parses "coil:0", "discrete:4", "holding:100" or "input:7".</summary>
    public static ModbusAddress Parse(string? address)
    {
        var text = (address ?? string.Empty).Trim();
        var separatorIndex = text.IndexOf(':');
        if (separatorIndex <= 0)
        {
            throw new DomainException(
                $"Modbus address '{address}' is invalid. Use table:offset, for example holding:100.");
        }
        var tableText = text[..separatorIndex].Trim().ToLowerInvariant();
        var offsetText = text[(separatorIndex + 1)..].Trim();

        ModbusTable table;
        switch (tableText)
        {
            case "coil":
            case "co":
                table = ModbusTable.Coil;
                break;
            case "discrete":
            case "di":
                table = ModbusTable.DiscreteInput;
                break;
            case "holding":
            case "hr":
                table = ModbusTable.HoldingRegister;
                break;
            case "input":
            case "ir":
                table = ModbusTable.InputRegister;
                break;
            default:
                throw new DomainException(
                    $"Modbus table '{tableText}' is unknown. Use coil, discrete, holding or input.");
        }

        var offsetIsValid = ushort.TryParse(
            offsetText,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var offset);
        if (!offsetIsValid)
        {
            throw new DomainException($"Modbus offset '{offsetText}' must be a whole number from 0 to 65535.");
        }
        return new ModbusAddress(table, offset);
    }
}

/// <summary>Validation of tag addresses per protocol, so mistakes are caught when the tag is saved.</summary>
public static class TagAddress
{
    public static string Validate(MachineProtocol protocol, string? address, TagDataType dataType, TagAccess access)
    {
        var text = Guard.Required(address, "Address", 300);
        var isWritable = access is TagAccess.Write or TagAccess.ReadWrite;
        switch (protocol)
        {
            case MachineProtocol.ModbusTcp:
            case MachineProtocol.ModbusRtu:
                ValidateModbus(text, dataType, isWritable);
                break;
            case MachineProtocol.OpcUa:
                ValidateOpcUa(text);
                break;
            case MachineProtocol.Mqtt:
                ValidateMqtt(text, isWritable);
                break;
            case MachineProtocol.Rest:
                if (isWritable)
                {
                    throw new DomainException("REST polling tags are read-only.");
                }
                break;
            case MachineProtocol.Simulator:
                if (!SimulatedSignals.Contains(text.ToLowerInvariant()))
                {
                    throw new DomainException(
                        $"Simulator signal '{text}' is unknown. Use one of: {string.Join(", ", SimulatedSignals)}.");
                }
                break;
        }
        return text;
    }

    public static readonly IReadOnlyList<string> SimulatedSignals =
    [
        "running", "fault", "setup", "good-count", "scrap-count", "cycle-time", "heartbeat", "temperature", "memory",
    ];

    private static void ValidateModbus(string address, TagDataType dataType, bool isWritable)
    {
        var modbusAddress = ModbusAddress.Parse(address);
        if (modbusAddress.IsBitTable && dataType != TagDataType.Boolean)
        {
            throw new DomainException("Coils and discrete inputs hold single bits: use data type Boolean.");
        }
        if (dataType == TagDataType.String)
        {
            throw new DomainException("String tags are not supported for Modbus.");
        }
        if (isWritable && !modbusAddress.IsWritable)
        {
            throw new DomainException("Discrete inputs and input registers are read-only.");
        }
        var lastRegister = modbusAddress.Offset + ModbusAddress.RegisterCount(dataType) - 1;
        if (!modbusAddress.IsBitTable && lastRegister > ushort.MaxValue)
        {
            throw new DomainException("The value runs past the last Modbus register (65535).");
        }
    }

    private static void ValidateOpcUa(string address)
    {
        var looksLikeNodeId = address.StartsWith("ns=", StringComparison.Ordinal)
            || address.StartsWith("i=", StringComparison.Ordinal)
            || address.StartsWith("s=", StringComparison.Ordinal)
            || address.StartsWith("nsu=", StringComparison.Ordinal);
        if (!looksLikeNodeId)
        {
            throw new DomainException(
                $"OPC UA node id '{address}' is invalid. Use for example ns=2;s=Line1.Counter or ns=3;i=1001.");
        }
    }

    private static void ValidateMqtt(string address, bool isWritable)
    {
        var topic = address;
        var jsonSeparatorIndex = address.IndexOf('#');
        if (jsonSeparatorIndex >= 0)
        {
            topic = address[..jsonSeparatorIndex];
        }
        if (topic.Length == 0)
        {
            throw new DomainException("The MQTT topic is empty.");
        }
        if (topic.Contains('+'))
        {
            throw new DomainException("A tag must name one MQTT topic; wildcards are not allowed.");
        }
        if (isWritable && jsonSeparatorIndex >= 0)
        {
            throw new DomainException("A writable MQTT tag publishes the whole payload; remove the JSON property.");
        }
    }
}
