using System.Text;
using MES.Domain.Common;

namespace MES.Domain.Serialization;

/// <summary>When the sequence of a serial number scheme starts again at its first number.</summary>
public enum SerialResetPolicy
{
    Never = 1,
    Yearly = 2,
    Monthly = 3,
    Daily = 4,
}

/// <summary>The values that fill the tokens of a serial number pattern.</summary>
public sealed record SerialNumberContext(
    DateTimeOffset NowUtc,
    string? OrderNumber,
    string? LineCode,
    string? PlantCode,
    string MaterialCode);

/// <summary>
/// How the serial numbers of one serial-controlled material are generated. The pattern holds fixed text and
/// tokens: {SEQ} (required, the running number, padded to the sequence length), {YYYY}, {YY}, {MM}, {DD},
/// {ORDER}, {LINE}, {PLANT} and {MATERIAL}. Example: "SN{YY}{MM}-{LINE}-{SEQ}" gives SN2612-L1-000042.
/// The sequence restarts according to the reset policy. Serial numbers are unique per material (unique index).
/// </summary>
public class SerialNumberScheme : TenantEntity
{
    public const int MaximumSerialLength = 50;
    private static readonly string[] KnownTokens = ["SEQ", "YYYY", "YY", "MM", "DD", "ORDER", "LINE", "PLANT", "MATERIAL"];

    private SerialNumberScheme() { }

    public SerialNumberScheme(Guid materialId, string pattern, int sequenceLength, int startAt, SerialResetPolicy resetPolicy)
    {
        MaterialId = materialId;
        Configure(pattern, sequenceLength, startAt, resetPolicy);
        NextSequence = StartAt;
    }

    public Guid MaterialId { get; private set; }
    public string Pattern { get; private set; } = default!;
    public int SequenceLength { get; private set; }
    public int StartAt { get; private set; }
    public SerialResetPolicy ResetPolicy { get; private set; }

    /// <summary>The next sequence value to hand out.</summary>
    public long NextSequence { get; private set; }

    /// <summary>The period (year, month or day) of the last allocation, used to restart the sequence.</summary>
    public string? PeriodKey { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Configure(string pattern, int sequenceLength, int startAt, SerialResetPolicy resetPolicy)
    {
        Pattern = ValidatePattern(pattern);
        if (sequenceLength is < 1 or > 12)
        {
            throw new DomainException("The sequence length must be between 1 and 12.");
        }
        if (startAt < 0)
        {
            throw new DomainException("The first sequence number cannot be negative.");
        }
        SequenceLength = sequenceLength;
        StartAt = startAt;
        ResetPolicy = resetPolicy;
        // A pattern that can never fit into the serial number column is refused now, not at the first allocation.
        var longestExample = Format(1, new SerialNumberContext(DateTimeOffset.UtcNow, new string('9', 20), new string('9', 8), new string('9', 8), new string('9', 20)));
        if (longestExample.Length > MaximumSerialLength)
        {
            throw new DomainException($"The pattern can produce serial numbers longer than {MaximumSerialLength} characters.");
        }
    }

    public void Activate(bool isActive) => IsActive = isActive;

    /// <summary>Reserves <paramref name="count"/> numbers and returns the first sequence value; restarts the sequence in a new period.</summary>
    public long Reserve(int count, DateTimeOffset nowUtc)
    {
        if (count < 1 || count > 10_000)
        {
            throw new DomainException("Between 1 and 10,000 serial numbers can be reserved at once.");
        }
        var periodKey = PeriodOf(nowUtc);
        if (PeriodKey != periodKey)
        {
            NextSequence = StartAt;
            PeriodKey = periodKey;
        }
        var first = NextSequence;
        NextSequence += count;
        return first;
    }

    public string Format(long sequence, SerialNumberContext context) => Render(Pattern, SequenceLength, sequence, context);

    public string PeriodOf(DateTimeOffset nowUtc) => ResetPolicy switch
    {
        SerialResetPolicy.Yearly => $"{nowUtc:yyyy}",
        SerialResetPolicy.Monthly => $"{nowUtc:yyyyMM}",
        SerialResetPolicy.Daily => $"{nowUtc:yyyyMMdd}",
        _ => "all",
    };

    /// <summary>Checks the pattern and returns it in upper case.</summary>
    public static string ValidatePattern(string? pattern)
    {
        var trimmed = (pattern ?? string.Empty).Trim().ToUpperInvariant();
        if (trimmed.Length == 0 || trimmed.Length > 100)
        {
            throw new DomainException("The pattern must have 1 to 100 characters.");
        }
        var tokenCount = 0;
        var position = 0;
        while (position < trimmed.Length)
        {
            var character = trimmed[position];
            if (character == '{')
            {
                var end = trimmed.IndexOf('}', position);
                if (end < 0)
                {
                    throw new DomainException("A '{' in the pattern has no closing '}'.");
                }
                var token = trimmed[(position + 1)..end];
                if (!KnownTokens.Contains(token))
                {
                    throw new DomainException($"Unknown token {{{token}}}. Use {string.Join(", ", KnownTokens.Select(known => "{" + known + "}"))}.");
                }
                if (token == "SEQ")
                {
                    tokenCount++;
                }
                position = end + 1;
                continue;
            }
            if (!(char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.' or '/'))
            {
                throw new DomainException($"The character '{character}' is not allowed in a serial number pattern.");
            }
            position++;
        }
        if (tokenCount != 1)
        {
            throw new DomainException("The pattern must contain {SEQ} exactly once.");
        }
        return trimmed;
    }

    public static string Render(string pattern, int sequenceLength, long sequence, SerialNumberContext context)
    {
        var builder = new StringBuilder();
        var position = 0;
        while (position < pattern.Length)
        {
            if (pattern[position] != '{')
            {
                builder.Append(pattern[position]);
                position++;
                continue;
            }
            var end = pattern.IndexOf('}', position);
            var token = pattern[(position + 1)..end];
            builder.Append(token switch
            {
                "SEQ" => sequence.ToString().PadLeft(sequenceLength, '0'),
                "YYYY" => $"{context.NowUtc:yyyy}",
                "YY" => $"{context.NowUtc:yy}",
                "MM" => $"{context.NowUtc:MM}",
                "DD" => $"{context.NowUtc:dd}",
                "ORDER" => context.OrderNumber ?? "NOORDER",
                "LINE" => context.LineCode ?? "NOLINE",
                "PLANT" => context.PlantCode ?? "NOPLANT",
                _ => context.MaterialCode,
            });
            position = end + 1;
        }
        return builder.ToString().ToUpperInvariant();
    }
}

public enum DefectGranularity
{
    /// <summary>No rule: a defect may be logged with or without order and serial number.</summary>
    Unspecified = 0,

    /// <summary>Defects are logged against the production order (work order); a serial number is optional.</summary>
    Order = 1,

    /// <summary>Defects are logged against individual units: a serial number is required.</summary>
    Unit = 2,
}

public enum DefectGranularityScope
{
    Plant = 1,
    ProductionLine = 2,
    Product = 3,
}

/// <summary>
/// Says at which level defects are logged for a plant, a production line or a product. The most specific rule
/// wins: product, then line, then plant.
/// </summary>
public class DefectGranularityRule : TenantEntity
{
    private DefectGranularityRule() { }

    public DefectGranularityRule(DefectGranularityScope scope, Guid scopeId, DefectGranularity granularity)
    {
        Scope = scope;
        ScopeId = scopeId == Guid.Empty ? throw new DomainException("Choose the plant, line or product.") : scopeId;
        Set(granularity);
    }

    public DefectGranularityScope Scope { get; private set; }
    public Guid ScopeId { get; private set; }
    public DefectGranularity Granularity { get; private set; }

    public void Set(DefectGranularity granularity)
    {
        if (granularity == DefectGranularity.Unspecified)
        {
            throw new DomainException("Delete the rule to go back to no rule.");
        }
        Granularity = granularity;
    }
}
