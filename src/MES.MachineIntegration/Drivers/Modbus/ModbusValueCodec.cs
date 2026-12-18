using System.Buffers.Binary;
using System.Globalization;
using MES.Domain.Machines;

namespace MES.MachineIntegration.Drivers.Modbus;

/// <summary>
/// Converts between Modbus registers and typed values. Registers are big-endian 16-bit words; multi-register values
/// put the high word first unless the connection option "wordOrder" is "LowFirst" (common on some PLCs).
/// </summary>
public static class ModbusValueCodec
{
    public static string Decode(ReadOnlySpan<ushort> registers, TagDataType dataType, bool lowWordFirst)
    {
        var registerCount = Domain.Machines.ModbusAddress.RegisterCount(dataType);
        if (registers.Length < registerCount)
        {
            throw new InvalidDataException($"{dataType} needs {registerCount} registers.");
        }
        Span<byte> bytes = stackalloc byte[registerCount * 2];
        for (var registerIndex = 0; registerIndex < registerCount; registerIndex++)
        {
            int sourceIndex;
            if (lowWordFirst)
            {
                sourceIndex = registerCount - 1 - registerIndex;
            }
            else
            {
                sourceIndex = registerIndex;
            }
            BinaryPrimitives.WriteUInt16BigEndian(bytes.Slice(registerIndex * 2, 2), registers[sourceIndex]);
        }

        switch (dataType)
        {
            case TagDataType.Boolean:
                return (BinaryPrimitives.ReadUInt16BigEndian(bytes) != 0) ? "true" : "false";
            case TagDataType.Int16:
                return BinaryPrimitives.ReadInt16BigEndian(bytes).ToString(CultureInfo.InvariantCulture);
            case TagDataType.UInt16:
                return BinaryPrimitives.ReadUInt16BigEndian(bytes).ToString(CultureInfo.InvariantCulture);
            case TagDataType.Int32:
                return BinaryPrimitives.ReadInt32BigEndian(bytes).ToString(CultureInfo.InvariantCulture);
            case TagDataType.UInt32:
                return BinaryPrimitives.ReadUInt32BigEndian(bytes).ToString(CultureInfo.InvariantCulture);
            case TagDataType.Int64:
                return BinaryPrimitives.ReadInt64BigEndian(bytes).ToString(CultureInfo.InvariantCulture);
            case TagDataType.Float32:
                return BinaryPrimitives.ReadSingleBigEndian(bytes).ToString("R", CultureInfo.InvariantCulture);
            case TagDataType.Float64:
                return BinaryPrimitives.ReadDoubleBigEndian(bytes).ToString("R", CultureInfo.InvariantCulture);
            default:
                throw new NotSupportedException($"{dataType} is not supported for Modbus registers.");
        }
    }

    public static ushort[] Encode(string value, TagDataType dataType, bool lowWordFirst)
    {
        var registerCount = Domain.Machines.ModbusAddress.RegisterCount(dataType);
        var bytes = new byte[registerCount * 2];
        var text = value.Trim();
        switch (dataType)
        {
            case TagDataType.Boolean:
                var isTrue = SignalProcessing.IsTrue(text);
                BinaryPrimitives.WriteUInt16BigEndian(bytes, (ushort)(isTrue ? 1 : 0));
                break;
            case TagDataType.Int16:
                BinaryPrimitives.WriteInt16BigEndian(bytes, short.Parse(text, CultureInfo.InvariantCulture));
                break;
            case TagDataType.UInt16:
                BinaryPrimitives.WriteUInt16BigEndian(bytes, ushort.Parse(text, CultureInfo.InvariantCulture));
                break;
            case TagDataType.Int32:
                BinaryPrimitives.WriteInt32BigEndian(bytes, int.Parse(text, CultureInfo.InvariantCulture));
                break;
            case TagDataType.UInt32:
                BinaryPrimitives.WriteUInt32BigEndian(bytes, uint.Parse(text, CultureInfo.InvariantCulture));
                break;
            case TagDataType.Int64:
                BinaryPrimitives.WriteInt64BigEndian(bytes, long.Parse(text, CultureInfo.InvariantCulture));
                break;
            case TagDataType.Float32:
                BinaryPrimitives.WriteSingleBigEndian(bytes, float.Parse(text, CultureInfo.InvariantCulture));
                break;
            case TagDataType.Float64:
                BinaryPrimitives.WriteDoubleBigEndian(bytes, double.Parse(text, CultureInfo.InvariantCulture));
                break;
            default:
                throw new NotSupportedException($"{dataType} is not supported for Modbus registers.");
        }

        var registers = new ushort[registerCount];
        for (var registerIndex = 0; registerIndex < registerCount; registerIndex++)
        {
            var word = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(registerIndex * 2, 2));
            int targetIndex;
            if (lowWordFirst)
            {
                targetIndex = registerCount - 1 - registerIndex;
            }
            else
            {
                targetIndex = registerIndex;
            }
            registers[targetIndex] = word;
        }
        return registers;
    }
}
