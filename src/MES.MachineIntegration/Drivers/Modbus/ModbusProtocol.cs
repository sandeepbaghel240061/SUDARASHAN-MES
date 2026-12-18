using System.Buffers.Binary;

namespace MES.MachineIntegration.Drivers.Modbus;

/// <summary>Modbus function codes used by the driver.</summary>
public static class ModbusFunction
{
    public const byte ReadCoils = 1;
    public const byte ReadDiscreteInputs = 2;
    public const byte ReadHoldingRegisters = 3;
    public const byte ReadInputRegisters = 4;
    public const byte WriteSingleCoil = 5;
    public const byte WriteSingleRegister = 6;
    public const byte WriteMultipleRegisters = 16;

    public const int MaximumRegistersPerRead = 125;
    public const int MaximumBitsPerRead = 2000;
    public const int MaximumRegistersPerWrite = 123;
}

/// <summary>A Modbus exception response from the device.</summary>
public sealed class ModbusDeviceException(byte functionCode, byte exceptionCode)
    : Exception($"The device answered function {functionCode} with Modbus exception {exceptionCode} ({Describe(exceptionCode)}).")
{
    public byte FunctionCode { get; } = functionCode;
    public byte ExceptionCode { get; } = exceptionCode;

    public static string Describe(byte exceptionCode)
    {
        switch (exceptionCode)
        {
            case 1:
                return "illegal function";
            case 2:
                return "illegal data address";
            case 3:
                return "illegal data value";
            case 4:
                return "device failure";
            case 5:
                return "acknowledge";
            case 6:
                return "device busy";
            case 10:
                return "gateway path unavailable";
            case 11:
                return "gateway target did not respond";
            default:
                return "unknown";
        }
    }
}

/// <summary>
/// Builds and parses Modbus protocol data units (PDU: function code and data), the part shared by Modbus TCP and RTU,
/// plus the RTU checksum (CRC-16/MODBUS).
/// </summary>
public static class ModbusPdu
{
    public static byte[] ReadRequest(byte functionCode, ushort startAddress, ushort quantity)
    {
        var pdu = new byte[5];
        pdu[0] = functionCode;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), startAddress);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), quantity);
        return pdu;
    }

    public static byte[] WriteSingleCoilRequest(ushort address, bool value)
    {
        var pdu = new byte[5];
        pdu[0] = ModbusFunction.WriteSingleCoil;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), address);
        ushort coilValue;
        if (value)
        {
            coilValue = 0xFF00;
        }
        else
        {
            coilValue = 0x0000;
        }
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), coilValue);
        return pdu;
    }

    public static byte[] WriteSingleRegisterRequest(ushort address, ushort value)
    {
        var pdu = new byte[5];
        pdu[0] = ModbusFunction.WriteSingleRegister;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), address);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), value);
        return pdu;
    }

    public static byte[] WriteMultipleRegistersRequest(ushort startAddress, IReadOnlyList<ushort> registers)
    {
        if (registers.Count == 0 || registers.Count > ModbusFunction.MaximumRegistersPerWrite)
        {
            throw new ArgumentOutOfRangeException(nameof(registers), "Between 1 and 123 registers can be written at once.");
        }
        var byteCount = registers.Count * 2;
        var pdu = new byte[6 + byteCount];
        pdu[0] = ModbusFunction.WriteMultipleRegisters;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), startAddress);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), (ushort)registers.Count);
        pdu[5] = (byte)byteCount;
        for (var registerIndex = 0; registerIndex < registers.Count; registerIndex++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(6 + registerIndex * 2), registers[registerIndex]);
        }
        return pdu;
    }

    /// <summary>Throws <see cref="ModbusDeviceException"/> for an exception response, or when the function does not match.</summary>
    public static void EnsureSuccess(byte expectedFunctionCode, ReadOnlySpan<byte> responsePdu)
    {
        if (responsePdu.Length < 2)
        {
            throw new InvalidDataException("The Modbus response is too short.");
        }
        var functionCode = responsePdu[0];
        if (functionCode == (expectedFunctionCode | 0x80))
        {
            throw new ModbusDeviceException(expectedFunctionCode, responsePdu[1]);
        }
        if (functionCode != expectedFunctionCode)
        {
            throw new InvalidDataException(
                $"The Modbus response has function {functionCode}, expected {expectedFunctionCode}.");
        }
    }

    public static bool[] ParseBits(ReadOnlySpan<byte> responsePdu, byte functionCode, int quantity)
    {
        EnsureSuccess(functionCode, responsePdu);
        var byteCount = responsePdu[1];
        var expectedByteCount = (quantity + 7) / 8;
        if (byteCount < expectedByteCount || responsePdu.Length < 2 + byteCount)
        {
            throw new InvalidDataException("The Modbus response holds fewer bits than requested.");
        }
        var bits = new bool[quantity];
        for (var bitIndex = 0; bitIndex < quantity; bitIndex++)
        {
            var dataByte = responsePdu[2 + bitIndex / 8];
            var mask = 1 << (bitIndex % 8);
            bits[bitIndex] = (dataByte & mask) != 0;
        }
        return bits;
    }

    public static ushort[] ParseRegisters(ReadOnlySpan<byte> responsePdu, byte functionCode, int quantity)
    {
        EnsureSuccess(functionCode, responsePdu);
        var byteCount = responsePdu[1];
        if (byteCount != quantity * 2 || responsePdu.Length < 2 + byteCount)
        {
            throw new InvalidDataException("The Modbus response holds a different number of registers than requested.");
        }
        var registers = new ushort[quantity];
        for (var registerIndex = 0; registerIndex < quantity; registerIndex++)
        {
            registers[registerIndex] = BinaryPrimitives.ReadUInt16BigEndian(responsePdu.Slice(2 + registerIndex * 2, 2));
        }
        return registers;
    }

    /// <summary>CRC-16/MODBUS (polynomial 0xA001 reflected, initial value 0xFFFF). Sent low byte first.</summary>
    public static ushort Crc16(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (var dataByte in data)
        {
            crc ^= dataByte;
            for (var bitIndex = 0; bitIndex < 8; bitIndex++)
            {
                var lowestBitSet = (crc & 0x0001) != 0;
                crc >>= 1;
                if (lowestBitSet)
                {
                    crc ^= 0xA001;
                }
            }
        }
        return crc;
    }

    /// <summary>Length of the response PDU that follows the function code, or -1 when the byte-count byte decides it.</summary>
    public static int FixedResponseDataLength(byte functionCode)
    {
        switch (functionCode)
        {
            case ModbusFunction.WriteSingleCoil:
            case ModbusFunction.WriteSingleRegister:
            case ModbusFunction.WriteMultipleRegisters:
                return 4;
            default:
                return -1;
        }
    }
}
