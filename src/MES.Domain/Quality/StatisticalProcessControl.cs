namespace MES.Domain.Quality;

/// <summary>Kind of control chart.</summary>
public enum ControlChartType
{
    /// <summary>Individuals and moving range (subgroup size 1).</summary>
    IndividualsMovingRange = 1,
    /// <summary>Subgroup averages and ranges (subgroup size 2 to 10).</summary>
    AverageRange = 2,
    /// <summary>Subgroup averages and standard deviations (subgroup size above 10).</summary>
    AverageStandardDeviation = 3,
    /// <summary>Proportion defective of attribute inspections (subgroup sizes may differ).</summary>
    ProportionDefective = 4,
}

/// <summary>A run rule (Western Electric / Nelson rules) that signals a process out of statistical control.</summary>
public enum RunRule
{
    /// <summary>One point beyond the 3-sigma control limits.</summary>
    BeyondControlLimits = 1,
    /// <summary>Nine points in a row on the same side of the center line.</summary>
    NineOnOneSide = 2,
    /// <summary>Six points in a row steadily increasing or decreasing.</summary>
    SixTrending = 3,
    /// <summary>Fourteen points in a row alternating up and down.</summary>
    FourteenAlternating = 4,
    /// <summary>Two out of three points beyond 2 sigma on the same side.</summary>
    TwoOfThreeBeyondTwoSigma = 5,
    /// <summary>Four out of five points beyond 1 sigma on the same side.</summary>
    FourOfFiveBeyondOneSigma = 6,
    /// <summary>Fifteen points in a row within 1 sigma (stratification).</summary>
    FifteenWithinOneSigma = 7,
    /// <summary>Eight points in a row beyond 1 sigma on either side (mixture).</summary>
    EightBeyondOneSigma = 8,
}

/// <summary>One plotted point of a chart.</summary>
/// <param name="Index">Position on the chart, starting at 1.</param>
/// <param name="Value">The plotted statistic (value, subgroup average or proportion).</param>
/// <param name="UpperControlLimit">Upper control limit at this point (they differ per point on a p-chart).</param>
/// <param name="LowerControlLimit">Lower control limit at this point.</param>
/// <param name="Size">Number of values in the subgroup (or units inspected on a p-chart).</param>
/// <param name="TimestampUtc">When the (last) value of the point was recorded.</param>
/// <param name="Label">Optional label, for example a serial number or order number.</param>
public sealed record ChartPoint(
    int Index,
    double Value,
    double UpperControlLimit,
    double LowerControlLimit,
    int Size,
    DateTimeOffset? TimestampUtc,
    string? Label);

/// <summary>A run-rule signal at a chart point.</summary>
public sealed record RuleViolation(int PointIndex, RunRule Rule, string Description);

/// <summary>A control chart with its center line and limits.</summary>
public sealed record ControlChart(
    string Title,
    double CenterLine,
    double UpperControlLimit,
    double LowerControlLimit,
    IReadOnlyList<ChartPoint> Points,
    IReadOnlyList<RuleViolation> Violations);

/// <summary>Process capability against the specification limits.</summary>
/// <param name="Mean">Average of all values.</param>
/// <param name="WithinSigma">Short-term standard deviation estimated from the ranges or standard deviations of the subgroups.</param>
/// <param name="OverallSigma">Long-term (sample) standard deviation of all values.</param>
/// <param name="Cp">Potential capability (within sigma); null without both specification limits.</param>
/// <param name="Cpk">Capability including centering (within sigma); null without a specification limit.</param>
/// <param name="Pp">Potential performance (overall sigma); null without both specification limits.</param>
/// <param name="Ppk">Performance including centering (overall sigma); null without a specification limit.</param>
/// <param name="ValuesOutsideSpecification">Number of values outside the specification limits.</param>
/// <param name="ValueCount">Number of values analysed.</param>
public sealed record ProcessCapability(
    double Mean,
    double WithinSigma,
    double OverallSigma,
    double? Cp,
    double? Cpk,
    double? Pp,
    double? Ppk,
    int ValuesOutsideSpecification,
    int ValueCount);

/// <summary>The analysis of a variable characteristic: location chart, dispersion chart and capability.</summary>
public sealed record VariableChartAnalysis(
    ControlChartType ChartType,
    int SubgroupSize,
    ControlChart LocationChart,
    ControlChart DispersionChart,
    ProcessCapability Capability);

/// <summary>A value to chart, in time order.</summary>
public sealed record SpcValue(double Value, DateTimeOffset TimestampUtc, string? Label);

/// <summary>An attribute inspection to chart on a p-chart: inspected and defective units.</summary>
public sealed record SpcAttributeSample(int InspectedCount, int DefectiveCount, DateTimeOffset TimestampUtc, string? Label);

/// <summary>
/// Statistical process control calculations: Shewhart control charts (I-MR, X̄-R, X̄-S, p), the Western Electric /
/// Nelson run rules and process capability (Cp, Cpk, Pp, Ppk). Limits are calculated from the data given (phase I
/// study). Pure functions without state, so every number can be checked in unit tests.
/// </summary>
public static class StatisticalProcessControl
{
    /// <summary>Bias correction factor d2 (expected range of n normal values in units of sigma), n = 2..10.</summary>
    private static readonly double[] RangeFactorD2 = [0, 0, 1.128, 1.693, 2.059, 2.326, 2.534, 2.704, 2.847, 2.970, 3.078];

    /// <summary>Factor d3 (standard deviation of the range in units of sigma), n = 2..10.</summary>
    private static readonly double[] RangeFactorD3 = [0, 0, 0.853, 0.888, 0.880, 0.864, 0.848, 0.833, 0.820, 0.808, 0.797];

    public const int MinimumValueCount = 2;
    public const int LargestRangeSubgroup = 10;
    public const int LargestSubgroup = 25;

    /// <summary>Chooses the chart for a subgroup size: I-MR for 1, X̄-R up to 10, X̄-S above.</summary>
    public static ControlChartType ChartTypeFor(int subgroupSize)
    {
        if (subgroupSize <= 1)
        {
            return ControlChartType.IndividualsMovingRange;
        }
        if (subgroupSize <= LargestRangeSubgroup)
        {
            return ControlChartType.AverageRange;
        }
        return ControlChartType.AverageStandardDeviation;
    }

    /// <summary>
    /// Analyses measured values in time order. Values are grouped into consecutive subgroups of
    /// <paramref name="subgroupSize"/>; an incomplete last subgroup is left out.
    /// </summary>
    public static VariableChartAnalysis AnalyseVariable(
        IReadOnlyList<SpcValue> values,
        int subgroupSize,
        double? lowerSpecificationLimit,
        double? upperSpecificationLimit)
    {
        if (subgroupSize < 1 || subgroupSize > LargestSubgroup)
        {
            throw new ArgumentOutOfRangeException(nameof(subgroupSize), $"The subgroup size must be between 1 and {LargestSubgroup}.");
        }
        var chartType = ChartTypeFor(subgroupSize);
        var completeSubgroupCount = values.Count / subgroupSize;
        var minimumSubgroups = subgroupSize == 1 ? MinimumValueCount : 2;
        if (completeSubgroupCount < minimumSubgroups)
        {
            throw new InvalidOperationException(
                $"At least {minimumSubgroups * subgroupSize} values are needed for a chart with subgroups of {subgroupSize}.");
        }
        var usedValues = values.Take(completeSubgroupCount * subgroupSize).ToList();
        switch (chartType)
        {
            case ControlChartType.IndividualsMovingRange:
                return IndividualsMovingRange(usedValues, lowerSpecificationLimit, upperSpecificationLimit);
            case ControlChartType.AverageRange:
                return AverageRange(usedValues, subgroupSize, lowerSpecificationLimit, upperSpecificationLimit);
            default:
                return AverageStandardDeviation(usedValues, subgroupSize, lowerSpecificationLimit, upperSpecificationLimit);
        }
    }

    /// <summary>p-chart of attribute inspections with limits per point (they depend on the units inspected).</summary>
    public static ControlChart ProportionDefective(IReadOnlyList<SpcAttributeSample> samples)
    {
        var usableSamples = samples.Where(sample => sample.InspectedCount > 0).ToList();
        if (usableSamples.Count < 2)
        {
            throw new InvalidOperationException("At least two inspections are needed for a p-chart.");
        }
        var totalInspected = usableSamples.Sum(sample => (double)sample.InspectedCount);
        var totalDefective = usableSamples.Sum(sample => (double)sample.DefectiveCount);
        var averageProportion = totalDefective / totalInspected;
        var points = new List<ChartPoint>();
        var index = 1;
        foreach (var sample in usableSamples)
        {
            var proportion = (double)sample.DefectiveCount / sample.InspectedCount;
            var sigma = Math.Sqrt(averageProportion * (1 - averageProportion) / sample.InspectedCount);
            var upperLimit = Math.Min(1, averageProportion + 3 * sigma);
            var lowerLimit = Math.Max(0, averageProportion - 3 * sigma);
            points.Add(new ChartPoint(index, proportion, upperLimit, lowerLimit, sample.InspectedCount, sample.TimestampUtc, sample.Label));
            index = index + 1;
        }
        // Run rules need constant limits; on a p-chart only points beyond their own limits are signalled.
        var violations = new List<RuleViolation>();
        foreach (var point in points)
        {
            if (point.Value > point.UpperControlLimit || point.Value < point.LowerControlLimit)
            {
                violations.Add(new RuleViolation(point.Index, RunRule.BeyondControlLimits, Describe(RunRule.BeyondControlLimits)));
            }
        }
        var averageSize = totalInspected / usableSamples.Count;
        var averageSigma = Math.Sqrt(averageProportion * (1 - averageProportion) / averageSize);
        return new ControlChart(
            "p (proportion defective)",
            averageProportion,
            Math.Min(1, averageProportion + 3 * averageSigma),
            Math.Max(0, averageProportion - 3 * averageSigma),
            points,
            violations);
    }

    /// <summary>
    /// Applies the eight Western Electric / Nelson run rules to points with constant limits. The center line and
    /// sigma of the plotted statistic are taken from the chart (sigma = (UCL − CL) / 3). Each rule is reported at
    /// the point that completes its pattern.
    /// </summary>
    public static IReadOnlyList<RuleViolation> ApplyRunRules(IReadOnlyList<double> values, double centerLine, double sigma)
    {
        var violations = new List<RuleViolation>();
        if (sigma <= 0 || values.Count == 0)
        {
            return violations;
        }
        // Distance of each point from the center line in units of sigma.
        var zones = values.Select(value => (value - centerLine) / sigma).ToList();
        for (var index = 0; index < values.Count; index++)
        {
            var pointNumber = index + 1;
            if (Math.Abs(zones[index]) > 3)
            {
                Add(violations, pointNumber, RunRule.BeyondControlLimits);
            }
            if (index >= 8 && SameSide(zones, index - 8, index))
            {
                Add(violations, pointNumber, RunRule.NineOnOneSide);
            }
            if (index >= 5 && Trending(values, index - 5, index))
            {
                Add(violations, pointNumber, RunRule.SixTrending);
            }
            if (index >= 13 && Alternating(values, index - 13, index))
            {
                Add(violations, pointNumber, RunRule.FourteenAlternating);
            }
            if (index >= 2 && CountBeyondOnOneSide(zones, index - 2, index, 2) >= 2 && Math.Abs(zones[index]) > 2)
            {
                Add(violations, pointNumber, RunRule.TwoOfThreeBeyondTwoSigma);
            }
            if (index >= 4 && CountBeyondOnOneSide(zones, index - 4, index, 1) >= 4 && Math.Abs(zones[index]) > 1)
            {
                Add(violations, pointNumber, RunRule.FourOfFiveBeyondOneSigma);
            }
            if (index >= 14 && AllWithin(zones, index - 14, index, 1))
            {
                Add(violations, pointNumber, RunRule.FifteenWithinOneSigma);
            }
            if (index >= 7 && AllBeyond(zones, index - 7, index, 1))
            {
                Add(violations, pointNumber, RunRule.EightBeyondOneSigma);
            }
        }
        return violations;
    }

    /// <summary>Cp / Cpk with the within sigma and Pp / Ppk with the overall sigma. One-sided specifications give only the k indices.</summary>
    public static ProcessCapability Capability(
        IReadOnlyList<double> values,
        double withinSigma,
        double? lowerSpecificationLimit,
        double? upperSpecificationLimit)
    {
        var mean = values.Average();
        var overallSigma = SampleStandardDeviation(values);
        var outsideCount = values.Count(value =>
            (lowerSpecificationLimit is { } lower && value < lower) || (upperSpecificationLimit is { } upper && value > upper));
        double? potentialCapability = null;
        double? performanceCapability = null;
        if (lowerSpecificationLimit is { } lowerLimit && upperSpecificationLimit is { } upperLimit)
        {
            potentialCapability = Divide(upperLimit - lowerLimit, 6 * withinSigma);
            performanceCapability = Divide(upperLimit - lowerLimit, 6 * overallSigma);
        }
        var capabilityIndex = KIndex(mean, withinSigma, lowerSpecificationLimit, upperSpecificationLimit);
        var performanceIndex = KIndex(mean, overallSigma, lowerSpecificationLimit, upperSpecificationLimit);
        return new ProcessCapability(
            mean,
            withinSigma,
            overallSigma,
            potentialCapability,
            capabilityIndex,
            performanceCapability,
            performanceIndex,
            outsideCount,
            values.Count);
    }

    /// <summary>c4(n): bias correction of the sample standard deviation, √(2/(n−1)) · Γ(n/2) / Γ((n−1)/2).</summary>
    public static double C4(int subgroupSize)
    {
        if (subgroupSize < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(subgroupSize));
        }
        var logRatio = LogGamma(subgroupSize / 2.0) - LogGamma((subgroupSize - 1) / 2.0);
        return Math.Sqrt(2.0 / (subgroupSize - 1)) * Math.Exp(logRatio);
    }

    public static double D2(int subgroupSize)
    {
        return RangeFactorD2[CheckRangeSubgroup(subgroupSize)];
    }

    public static double SampleStandardDeviation(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
        {
            return 0;
        }
        var mean = values.Average();
        var sumOfSquares = values.Sum(value => (value - mean) * (value - mean));
        return Math.Sqrt(sumOfSquares / (values.Count - 1));
    }

    public static string Describe(RunRule rule)
    {
        switch (rule)
        {
            case RunRule.BeyondControlLimits:
                return "Point beyond a control limit";
            case RunRule.NineOnOneSide:
                return "9 points in a row on one side of the center line";
            case RunRule.SixTrending:
                return "6 points in a row steadily increasing or decreasing";
            case RunRule.FourteenAlternating:
                return "14 points in a row alternating up and down";
            case RunRule.TwoOfThreeBeyondTwoSigma:
                return "2 of 3 points beyond 2 sigma on one side";
            case RunRule.FourOfFiveBeyondOneSigma:
                return "4 of 5 points beyond 1 sigma on one side";
            case RunRule.FifteenWithinOneSigma:
                return "15 points in a row within 1 sigma";
            case RunRule.EightBeyondOneSigma:
                return "8 points in a row beyond 1 sigma on either side";
            default:
                return rule.ToString();
        }
    }

    // ---- charts ---------------------------------------------------------------------------------

    private static VariableChartAnalysis IndividualsMovingRange(
        IReadOnlyList<SpcValue> values,
        double? lowerSpecificationLimit,
        double? upperSpecificationLimit)
    {
        var plainValues = values.Select(value => value.Value).ToList();
        var mean = plainValues.Average();
        var movingRanges = new List<double>();
        for (var index = 1; index < plainValues.Count; index++)
        {
            movingRanges.Add(Math.Abs(plainValues[index] - plainValues[index - 1]));
        }
        var averageMovingRange = movingRanges.Average();
        var withinSigma = averageMovingRange / RangeFactorD2[2];
        var upperLimit = mean + 3 * withinSigma;
        var lowerLimit = mean - 3 * withinSigma;
        var individualsPoints = new List<ChartPoint>();
        for (var index = 0; index < values.Count; index++)
        {
            individualsPoints.Add(new ChartPoint(
                index + 1,
                values[index].Value,
                upperLimit,
                lowerLimit,
                1,
                values[index].TimestampUtc,
                values[index].Label));
        }
        var individualsChart = new ControlChart(
            "Individuals (X)",
            mean,
            upperLimit,
            lowerLimit,
            individualsPoints,
            ApplyRunRules(plainValues, mean, withinSigma));

        var rangeUpperLimit = averageMovingRange * (1 + 3 * RangeFactorD3[2] / RangeFactorD2[2]);
        var movingRangePoints = new List<ChartPoint>();
        for (var index = 0; index < movingRanges.Count; index++)
        {
            movingRangePoints.Add(new ChartPoint(
                index + 2,
                movingRanges[index],
                rangeUpperLimit,
                0,
                2,
                values[index + 1].TimestampUtc,
                values[index + 1].Label));
        }
        var movingRangeChart = new ControlChart(
            "Moving range (MR)",
            averageMovingRange,
            rangeUpperLimit,
            0,
            movingRangePoints,
            BeyondLimits(movingRangePoints));

        return new VariableChartAnalysis(
            ControlChartType.IndividualsMovingRange,
            1,
            individualsChart,
            movingRangeChart,
            Capability(plainValues, withinSigma, lowerSpecificationLimit, upperSpecificationLimit));
    }

    private static VariableChartAnalysis AverageRange(
        IReadOnlyList<SpcValue> values,
        int subgroupSize,
        double? lowerSpecificationLimit,
        double? upperSpecificationLimit)
    {
        var subgroups = Subgroups(values, subgroupSize);
        var averages = subgroups.Select(subgroup => subgroup.Average(value => value.Value)).ToList();
        var ranges = subgroups
            .Select(subgroup => subgroup.Max(value => value.Value) - subgroup.Min(value => value.Value))
            .ToList();
        var grandAverage = averages.Average();
        var averageRange = ranges.Average();
        var d2 = RangeFactorD2[subgroupSize];
        var d3 = RangeFactorD3[subgroupSize];
        var withinSigma = averageRange / d2;
        var sigmaOfAverages = withinSigma / Math.Sqrt(subgroupSize);
        var averageChart = SubgroupChart(
            "Subgroup average (X̄)",
            subgroups,
            averages,
            grandAverage,
            sigmaOfAverages,
            applyRunRules: true);
        var rangeLowerLimit = Math.Max(0, averageRange * (1 - 3 * d3 / d2));
        var rangeUpperLimit = averageRange * (1 + 3 * d3 / d2);
        var rangePoints = PointsWithLimits(subgroups, ranges, rangeUpperLimit, rangeLowerLimit);
        var rangeChart = new ControlChart("Range (R)", averageRange, rangeUpperLimit, rangeLowerLimit, rangePoints, BeyondLimits(rangePoints));
        var allValues = values.Select(value => value.Value).ToList();
        return new VariableChartAnalysis(
            ControlChartType.AverageRange,
            subgroupSize,
            averageChart,
            rangeChart,
            Capability(allValues, withinSigma, lowerSpecificationLimit, upperSpecificationLimit));
    }

    private static VariableChartAnalysis AverageStandardDeviation(
        IReadOnlyList<SpcValue> values,
        int subgroupSize,
        double? lowerSpecificationLimit,
        double? upperSpecificationLimit)
    {
        var subgroups = Subgroups(values, subgroupSize);
        var averages = subgroups.Select(subgroup => subgroup.Average(value => value.Value)).ToList();
        var deviations = subgroups
            .Select(subgroup => SampleStandardDeviation(subgroup.Select(value => value.Value).ToList()))
            .ToList();
        var grandAverage = averages.Average();
        var averageDeviation = deviations.Average();
        var c4 = C4(subgroupSize);
        var withinSigma = averageDeviation / c4;
        var sigmaOfAverages = withinSigma / Math.Sqrt(subgroupSize);
        var averageChart = SubgroupChart(
            "Subgroup average (X̄)",
            subgroups,
            averages,
            grandAverage,
            sigmaOfAverages,
            applyRunRules: true);
        var spread = 3 * Math.Sqrt(1 - c4 * c4) / c4;
        var deviationLowerLimit = Math.Max(0, averageDeviation * (1 - spread));
        var deviationUpperLimit = averageDeviation * (1 + spread);
        var deviationPoints = PointsWithLimits(subgroups, deviations, deviationUpperLimit, deviationLowerLimit);
        var deviationChart = new ControlChart(
            "Standard deviation (S)",
            averageDeviation,
            deviationUpperLimit,
            deviationLowerLimit,
            deviationPoints,
            BeyondLimits(deviationPoints));
        var allValues = values.Select(value => value.Value).ToList();
        return new VariableChartAnalysis(
            ControlChartType.AverageStandardDeviation,
            subgroupSize,
            averageChart,
            deviationChart,
            Capability(allValues, withinSigma, lowerSpecificationLimit, upperSpecificationLimit));
    }

    private static ControlChart SubgroupChart(
        string title,
        IReadOnlyList<IReadOnlyList<SpcValue>> subgroups,
        IReadOnlyList<double> statistics,
        double centerLine,
        double sigma,
        bool applyRunRules)
    {
        var upperLimit = centerLine + 3 * sigma;
        var lowerLimit = centerLine - 3 * sigma;
        var points = PointsWithLimits(subgroups, statistics, upperLimit, lowerLimit);
        IReadOnlyList<RuleViolation> violations;
        if (applyRunRules)
        {
            violations = ApplyRunRules(statistics, centerLine, sigma);
        }
        else
        {
            violations = BeyondLimits(points);
        }
        return new ControlChart(title, centerLine, upperLimit, lowerLimit, points, violations);
    }

    private static List<ChartPoint> PointsWithLimits(
        IReadOnlyList<IReadOnlyList<SpcValue>> subgroups,
        IReadOnlyList<double> statistics,
        double upperLimit,
        double lowerLimit)
    {
        var points = new List<ChartPoint>();
        for (var index = 0; index < subgroups.Count; index++)
        {
            var lastValueOfSubgroup = subgroups[index][^1];
            points.Add(new ChartPoint(
                index + 1,
                statistics[index],
                upperLimit,
                lowerLimit,
                subgroups[index].Count,
                lastValueOfSubgroup.TimestampUtc,
                lastValueOfSubgroup.Label));
        }
        return points;
    }

    private static List<RuleViolation> BeyondLimits(IReadOnlyList<ChartPoint> points)
    {
        var violations = new List<RuleViolation>();
        foreach (var point in points)
        {
            if (point.Value > point.UpperControlLimit || point.Value < point.LowerControlLimit)
            {
                violations.Add(new RuleViolation(point.Index, RunRule.BeyondControlLimits, Describe(RunRule.BeyondControlLimits)));
            }
        }
        return violations;
    }

    private static List<IReadOnlyList<SpcValue>> Subgroups(IReadOnlyList<SpcValue> values, int subgroupSize)
    {
        var subgroups = new List<IReadOnlyList<SpcValue>>();
        for (var start = 0; start + subgroupSize <= values.Count; start = start + subgroupSize)
        {
            var subgroup = new List<SpcValue>();
            for (var offset = 0; offset < subgroupSize; offset++)
            {
                subgroup.Add(values[start + offset]);
            }
            subgroups.Add(subgroup);
        }
        return subgroups;
    }

    // ---- run-rule helpers -----------------------------------------------------------------------

    private static void Add(List<RuleViolation> violations, int pointNumber, RunRule rule)
    {
        violations.Add(new RuleViolation(pointNumber, rule, Describe(rule)));
    }

    private static bool SameSide(IReadOnlyList<double> zones, int first, int last)
    {
        var allAbove = true;
        var allBelow = true;
        for (var index = first; index <= last; index++)
        {
            if (zones[index] <= 0)
            {
                allAbove = false;
            }
            if (zones[index] >= 0)
            {
                allBelow = false;
            }
        }
        return allAbove || allBelow;
    }

    private static bool Trending(IReadOnlyList<double> values, int first, int last)
    {
        var increasing = true;
        var decreasing = true;
        for (var index = first + 1; index <= last; index++)
        {
            if (values[index] <= values[index - 1])
            {
                increasing = false;
            }
            if (values[index] >= values[index - 1])
            {
                decreasing = false;
            }
        }
        return increasing || decreasing;
    }

    private static bool Alternating(IReadOnlyList<double> values, int first, int last)
    {
        for (var index = first + 2; index <= last; index++)
        {
            var previousStep = values[index - 1] - values[index - 2];
            var currentStep = values[index] - values[index - 1];
            if (previousStep == 0 || currentStep == 0)
            {
                return false;
            }
            var sameDirection = Math.Sign(previousStep) == Math.Sign(currentStep);
            if (sameDirection)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>The larger of the counts of points beyond the given sigma above and below the center line.</summary>
    private static int CountBeyondOnOneSide(IReadOnlyList<double> zones, int first, int last, double sigmaMultiple)
    {
        var aboveCount = 0;
        var belowCount = 0;
        for (var index = first; index <= last; index++)
        {
            if (zones[index] > sigmaMultiple)
            {
                aboveCount = aboveCount + 1;
            }
            if (zones[index] < -sigmaMultiple)
            {
                belowCount = belowCount + 1;
            }
        }
        // The last point must be on the side that has the count; checked by the caller through its own zone.
        if (zones[last] > 0)
        {
            return aboveCount;
        }
        return belowCount;
    }

    private static bool AllWithin(IReadOnlyList<double> zones, int first, int last, double sigmaMultiple)
    {
        for (var index = first; index <= last; index++)
        {
            if (Math.Abs(zones[index]) >= sigmaMultiple)
            {
                return false;
            }
        }
        return true;
    }

    private static bool AllBeyond(IReadOnlyList<double> zones, int first, int last, double sigmaMultiple)
    {
        for (var index = first; index <= last; index++)
        {
            if (Math.Abs(zones[index]) <= sigmaMultiple)
            {
                return false;
            }
        }
        return true;
    }

    // ---- numeric helpers ------------------------------------------------------------------------

    private static int CheckRangeSubgroup(int subgroupSize)
    {
        if (subgroupSize < 2 || subgroupSize > LargestRangeSubgroup)
        {
            throw new ArgumentOutOfRangeException(nameof(subgroupSize), "Range factors exist for subgroups of 2 to 10.");
        }
        return subgroupSize;
    }

    private static double? KIndex(double mean, double sigma, double? lowerLimit, double? upperLimit)
    {
        double? upperIndex = null;
        double? lowerIndex = null;
        if (upperLimit is { } upper)
        {
            upperIndex = Divide(upper - mean, 3 * sigma);
        }
        if (lowerLimit is { } lower)
        {
            lowerIndex = Divide(mean - lower, 3 * sigma);
        }
        if (upperIndex is { } upperValue && lowerIndex is { } lowerValue)
        {
            return Math.Min(upperValue, lowerValue);
        }
        return upperIndex ?? lowerIndex;
    }

    private static double? Divide(double numerator, double denominator)
    {
        if (denominator <= 0)
        {
            return null;
        }
        return numerator / denominator;
    }

    /// <summary>Natural logarithm of the gamma function (Lanczos approximation, g = 7, 9 terms).</summary>
    private static double LogGamma(double value)
    {
        double[] coefficients =
        [
            0.99999999999980993,
            676.5203681218851,
            -1259.1392167224028,
            771.32342877765313,
            -176.61502916214059,
            12.507343278686905,
            -0.13857109526572012,
            9.9843695780195716e-6,
            1.5056327351493116e-7,
        ];
        if (value < 0.5)
        {
            return Math.Log(Math.PI / Math.Sin(Math.PI * value)) - LogGamma(1 - value);
        }
        var shifted = value - 1;
        var series = coefficients[0];
        for (var index = 1; index < coefficients.Length; index++)
        {
            series = series + coefficients[index] / (shifted + index);
        }
        var term = shifted + 7.5;
        return 0.5 * Math.Log(2 * Math.PI) + (shifted + 0.5) * Math.Log(term) - term + Math.Log(series);
    }
}
