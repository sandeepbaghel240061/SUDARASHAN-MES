using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>Sample size and acceptance number that a sampling plan gives for one lot.</summary>
/// <param name="SampleSize">Number of units (or samples) to inspect.</param>
/// <param name="AcceptanceNumber">Most defective units that still accept the lot (Ac). One more rejects it (Re = Ac + 1).</param>
public sealed record SampleSpecification(int SampleSize, int AcceptanceNumber)
{
    public int RejectionNumber => AcceptanceNumber + 1;
}

/// <summary>
/// Rules that turn a lot size into a sample size and an acceptance number. Tables such as ISO 2859-1 / ANSI Z1.4
/// (general inspection level II, single sampling, normal inspection) are entered as lot-size rows, so the plant
/// keeps control of the AQL it agreed with its customers instead of relying on a hard-coded standard.
/// </summary>
public class SamplingPlan : TenantEntity
{
    private readonly List<SamplingPlanRow> _rows = [];

    private SamplingPlan() { }

    public SamplingPlan(
        string code,
        string name,
        SamplingMethod method,
        int? fixedSampleSize,
        decimal? samplePercent,
        int acceptanceNumber,
        string? description)
    {
        Code = Guard.Code(code, "Sampling plan code");
        Update(name, method, fixedSampleSize, samplePercent, acceptanceNumber, description);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public SamplingMethod Method { get; private set; }
    /// <summary>Sample size for <see cref="SamplingMethod.FixedSampleSize"/>.</summary>
    public int? FixedSampleSize { get; private set; }
    /// <summary>Percentage of the lot for <see cref="SamplingMethod.Percentage"/>.</summary>
    public decimal? SamplePercent { get; private set; }
    /// <summary>Acceptance number for every method except the lot-size table (whose rows carry their own).</summary>
    public int AcceptanceNumber { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<SamplingPlanRow> Rows => _rows;

    public void Update(
        string name,
        SamplingMethod method,
        int? fixedSampleSize,
        decimal? samplePercent,
        int acceptanceNumber,
        string? description)
    {
        Name = Guard.Required(name, "Name");
        if (acceptanceNumber < 0)
        {
            throw new DomainException("The acceptance number cannot be negative.");
        }
        switch (method)
        {
            case SamplingMethod.FixedSampleSize:
                if (fixedSampleSize is null or <= 0)
                {
                    throw new DomainException("A fixed sampling plan needs a sample size greater than zero.");
                }
                if (acceptanceNumber >= fixedSampleSize)
                {
                    throw new DomainException("The acceptance number must be smaller than the sample size.");
                }
                break;
            case SamplingMethod.Percentage:
                if (samplePercent is null or <= 0 or > 100)
                {
                    throw new DomainException("A percentage sampling plan needs a percentage above 0 and at most 100.");
                }
                break;
        }
        Method = method;
        FixedSampleSize = method == SamplingMethod.FixedSampleSize ? fixedSampleSize : null;
        SamplePercent = method == SamplingMethod.Percentage ? samplePercent : null;
        AcceptanceNumber = acceptanceNumber;
        Description = Guard.Optional(description, "Description", 1000);
    }

    public void SetActive(bool active)
    {
        IsActive = active;
    }

    /// <summary>Replaces the lot-size table. Ranges must not overlap; the last row may be open-ended.</summary>
    public void ReplaceRows(IReadOnlyList<SamplingPlanRowData> rows)
    {
        if (Method != SamplingMethod.LotSizeTable)
        {
            throw new DomainException("Only a lot-size table sampling plan has rows.");
        }
        var orderedRows = rows.OrderBy(row => row.FromLotSize).ToList();
        for (var index = 0; index < orderedRows.Count; index++)
        {
            var row = orderedRows[index];
            if (row.FromLotSize < 1)
            {
                throw new DomainException("Lot sizes start at 1.");
            }
            if (row.ToLotSize is { } toLotSize && toLotSize < row.FromLotSize)
            {
                throw new DomainException($"Row from {row.FromLotSize}: the upper lot size is below the lower one.");
            }
            if (row.SampleSize <= 0)
            {
                throw new DomainException($"Row from {row.FromLotSize}: the sample size must be greater than zero.");
            }
            if (row.AcceptanceNumber < 0 || row.AcceptanceNumber >= row.SampleSize)
            {
                throw new DomainException(
                    $"Row from {row.FromLotSize}: the acceptance number must be between 0 and the sample size minus 1.");
            }
            var isLastRow = index == orderedRows.Count - 1;
            if (!isLastRow)
            {
                var nextRow = orderedRows[index + 1];
                if (row.ToLotSize is null || row.ToLotSize >= nextRow.FromLotSize)
                {
                    throw new DomainException(
                        $"Lot-size rows overlap: the row from {row.FromLotSize} must end before {nextRow.FromLotSize}.");
                }
            }
        }
        _rows.Clear();
        foreach (var row in orderedRows)
        {
            _rows.Add(new SamplingPlanRow(Id, row.FromLotSize, row.ToLotSize, row.SampleSize, row.AcceptanceNumber));
        }
    }

    /// <summary>
    /// Sample size and acceptance number for a lot. The lot size is the lot quantity rounded up (at least 1); the
    /// sample never exceeds the lot size.
    /// </summary>
    public SampleSpecification Determine(decimal lotQuantity)
    {
        var lotSize = LotSizeOf(lotQuantity);
        switch (Method)
        {
            case SamplingMethod.FullInspection:
                return new SampleSpecification(lotSize, Math.Min(AcceptanceNumber, lotSize - 1));
            case SamplingMethod.FixedSampleSize:
            {
                var sampleSize = Math.Min(FixedSampleSize!.Value, lotSize);
                return new SampleSpecification(sampleSize, Math.Min(AcceptanceNumber, sampleSize - 1));
            }
            case SamplingMethod.Percentage:
            {
                var exactSampleSize = lotSize * SamplePercent!.Value / 100m;
                var sampleSize = (int)Math.Max(1, Math.Ceiling(exactSampleSize));
                sampleSize = Math.Min(sampleSize, lotSize);
                return new SampleSpecification(sampleSize, Math.Min(AcceptanceNumber, sampleSize - 1));
            }
            case SamplingMethod.LotSizeTable:
            {
                var matchingRow = _rows.FirstOrDefault(row => lotSize >= row.FromLotSize
                    && (row.ToLotSize is null || lotSize <= row.ToLotSize));
                if (matchingRow is null)
                {
                    throw new DomainException($"Sampling plan {Code} has no row for a lot size of {lotSize}.");
                }
                var sampleSize = Math.Min(matchingRow.SampleSize, lotSize);
                return new SampleSpecification(sampleSize, Math.Min(matchingRow.AcceptanceNumber, sampleSize - 1));
            }
            default:
                throw new DomainException($"Sampling method {Method} is not supported.");
        }
    }

    public static int LotSizeOf(decimal lotQuantity)
    {
        if (lotQuantity <= 0)
        {
            return 1;
        }
        var roundedUp = Math.Ceiling(lotQuantity);
        if (roundedUp > int.MaxValue)
        {
            return int.MaxValue;
        }
        return (int)roundedUp;
    }
}

public sealed record SamplingPlanRowData(int FromLotSize, int? ToLotSize, int SampleSize, int AcceptanceNumber);

/// <summary>One lot-size range of a sampling table.</summary>
public class SamplingPlanRow : Entity
{
    private SamplingPlanRow() { }

    internal SamplingPlanRow(Guid samplingPlanId, int fromLotSize, int? toLotSize, int sampleSize, int acceptanceNumber)
    {
        SamplingPlanId = samplingPlanId;
        FromLotSize = fromLotSize;
        ToLotSize = toLotSize;
        SampleSize = sampleSize;
        AcceptanceNumber = acceptanceNumber;
    }

    public Guid SamplingPlanId { get; private set; }
    public int FromLotSize { get; private set; }
    /// <summary>Null for the last, open-ended row.</summary>
    public int? ToLotSize { get; private set; }
    public int SampleSize { get; private set; }
    public int AcceptanceNumber { get; private set; }
}
