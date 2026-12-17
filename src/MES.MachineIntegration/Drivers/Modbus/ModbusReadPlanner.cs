using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using ModbusAddress = MES.Domain.Machines.ModbusAddress;

namespace MES.MachineIntegration.Drivers.Modbus;

/// <summary>One tag inside a read block.</summary>
public sealed record PlannedTag(EdgeTagDefinition Tag, ModbusAddress Address, int Length);

/// <summary>One Modbus read request covering several tags of the same table.</summary>
public sealed record ReadBlock(ModbusTable Table, ushort StartAddress, ushort Quantity, IReadOnlyList<PlannedTag> Tags);

/// <summary>
/// Groups tags into as few read requests as possible: tags of the same table whose addresses are close together
/// (gaps up to <see cref="MaximumGap"/>) are read in one request, within the protocol limits per request.
/// </summary>
public static class ModbusReadPlanner
{
    public const int MaximumGap = 16;

    public static IReadOnlyList<ReadBlock> Plan(IEnumerable<EdgeTagDefinition> tags)
    {
        var plannedTags = new List<PlannedTag>();
        foreach (var tag in tags)
        {
            var address = ModbusAddress.Parse(tag.Address);
            int length;
            if (address.IsBitTable)
            {
                length = 1;
            }
            else
            {
                length = ModbusAddress.RegisterCount(tag.DataType);
            }
            plannedTags.Add(new PlannedTag(tag, address, length));
        }

        var blocks = new List<ReadBlock>();
        var tagsByTable = plannedTags.GroupBy(plannedTag => plannedTag.Address.Table);
        foreach (var tableGroup in tagsByTable)
        {
            var table = tableGroup.Key;
            int maximumQuantity;
            if (table is ModbusTable.Coil or ModbusTable.DiscreteInput)
            {
                maximumQuantity = ModbusFunction.MaximumBitsPerRead;
            }
            else
            {
                maximumQuantity = ModbusFunction.MaximumRegistersPerRead;
            }

            var sortedTags = tableGroup.OrderBy(plannedTag => plannedTag.Address.Offset).ToList();
            var currentTags = new List<PlannedTag>();
            var blockStart = 0;
            var blockEnd = 0;
            foreach (var plannedTag in sortedTags)
            {
                var tagStart = (int)plannedTag.Address.Offset;
                var tagEnd = tagStart + plannedTag.Length;
                if (currentTags.Count == 0)
                {
                    currentTags.Add(plannedTag);
                    blockStart = tagStart;
                    blockEnd = tagEnd;
                    continue;
                }
                var gap = tagStart - blockEnd;
                var newEnd = Math.Max(blockEnd, tagEnd);
                var fitsInBlock = gap <= MaximumGap && newEnd - blockStart <= maximumQuantity;
                if (fitsInBlock)
                {
                    currentTags.Add(plannedTag);
                    blockEnd = newEnd;
                    continue;
                }
                blocks.Add(new ReadBlock(table, (ushort)blockStart, (ushort)(blockEnd - blockStart), currentTags));
                currentTags = [plannedTag];
                blockStart = tagStart;
                blockEnd = tagEnd;
            }
            if (currentTags.Count > 0)
            {
                blocks.Add(new ReadBlock(table, (ushort)blockStart, (ushort)(blockEnd - blockStart), currentTags));
            }
        }
        return blocks;
    }

    public static byte ReadFunction(ModbusTable table)
    {
        switch (table)
        {
            case ModbusTable.Coil:
                return ModbusFunction.ReadCoils;
            case ModbusTable.DiscreteInput:
                return ModbusFunction.ReadDiscreteInputs;
            case ModbusTable.HoldingRegister:
                return ModbusFunction.ReadHoldingRegisters;
            default:
                return ModbusFunction.ReadInputRegisters;
        }
    }
}
