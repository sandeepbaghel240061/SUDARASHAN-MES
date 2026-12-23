namespace MES.PerformanceTests;

/// <summary>Collects request durations and reports percentiles. Safe to call from many threads.</summary>
public sealed class LatencyStatistics
{
    private readonly List<double> durationsInMilliseconds = new();
    private readonly object syncLock = new();
    private long failureCount;

    public long RequestCount
    {
        get
        {
            lock (syncLock)
            {
                return durationsInMilliseconds.Count;
            }
        }
    }

    public long FailureCount => Interlocked.Read(ref failureCount);

    public void Record(double durationInMilliseconds, bool succeeded)
    {
        lock (syncLock)
        {
            durationsInMilliseconds.Add(durationInMilliseconds);
        }

        if (!succeeded)
        {
            Interlocked.Increment(ref failureCount);
        }
    }

    public double ErrorPercent
    {
        get
        {
            var total = RequestCount;
            return total == 0 ? 0 : 100.0 * FailureCount / total;
        }
    }

    public double Average
    {
        get
        {
            lock (syncLock)
            {
                return durationsInMilliseconds.Count == 0 ? 0 : durationsInMilliseconds.Average();
            }
        }
    }

    public double Maximum
    {
        get
        {
            lock (syncLock)
            {
                return durationsInMilliseconds.Count == 0 ? 0 : durationsInMilliseconds.Max();
            }
        }
    }

    /// <summary>Nearest-rank percentile. percentile is between 0 and 100.</summary>
    public double Percentile(double percentile)
    {
        if (percentile < 0 || percentile > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percentile), "A percentile is between 0 and 100.");
        }

        double[] sortedDurations;
        lock (syncLock)
        {
            if (durationsInMilliseconds.Count == 0)
            {
                return 0;
            }

            sortedDurations = durationsInMilliseconds.OrderBy(duration => duration).ToArray();
        }

        var rank = (int)Math.Ceiling(percentile / 100.0 * sortedDurations.Length);
        var index = Math.Clamp(rank - 1, 0, sortedDurations.Length - 1);
        return sortedDurations[index];
    }
}
