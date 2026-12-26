using MES.Domain.Common;

namespace MES.Domain.Reporting;

public enum ReportFrequency
{
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
}

/// <summary>
/// Sends a saved report by e-mail on a fixed schedule (daily, weekly or monthly, at a full hour in UTC) as a CSV
/// attachment. The schedule keeps the time of its next run and the result of the last one.
/// </summary>
public class ReportSchedule : TenantEntity
{
    private ReportSchedule() { }

    public ReportSchedule(
        Guid reportDefinitionId,
        ReportFrequency frequency,
        int hourUtc,
        DayOfWeek? dayOfWeek,
        int? dayOfMonth,
        string recipients,
        string owner,
        DateTimeOffset now)
    {
        ReportDefinitionId = reportDefinitionId;
        Owner = Guard.Required(owner, "Owner", 256);
        Reconfigure(frequency, hourUtc, dayOfWeek, dayOfMonth, recipients, now);
        IsActive = true;
    }

    public Guid ReportDefinitionId { get; private set; }
    public ReportFrequency Frequency { get; private set; }
    public int HourUtc { get; private set; }
    public DayOfWeek? DayOfWeek { get; private set; }
    /// <summary>Day of the month, 1 to 28 (so every month has it).</summary>
    public int? DayOfMonth { get; private set; }
    /// <summary>E-mail addresses separated by semicolons.</summary>
    public string Recipients { get; private set; } = default!;
    public bool IsActive { get; private set; }
    public string Owner { get; private set; } = default!;
    public DateTimeOffset NextRunAtUtc { get; private set; }
    public DateTimeOffset? LastRunAtUtc { get; private set; }
    public bool? LastRunSucceeded { get; private set; }
    public string? LastError { get; private set; }

    public IReadOnlyList<string> RecipientList =>
        Recipients.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public void Reconfigure(ReportFrequency frequency, int hourUtc, DayOfWeek? dayOfWeek, int? dayOfMonth, string recipients, DateTimeOffset now)
    {
        if (hourUtc is < 0 or > 23)
        {
            throw new DomainException("The hour must be between 0 and 23 (UTC).");
        }
        if (frequency == ReportFrequency.Weekly && dayOfWeek is null)
        {
            throw new DomainException("A weekly schedule needs a day of the week.");
        }
        if (frequency == ReportFrequency.Monthly && dayOfMonth is null or < 1 or > 28)
        {
            throw new DomainException("A monthly schedule needs a day of the month between 1 and 28.");
        }
        var addresses = (recipients ?? string.Empty)
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(address => address.ToLowerInvariant())
            .Distinct()
            .ToList();
        if (addresses.Count == 0 || addresses.Count > 20)
        {
            throw new DomainException("Give between 1 and 20 e-mail addresses.");
        }
        foreach (var address in addresses)
        {
            if (!IsPlausibleAddress(address))
            {
                throw new DomainException($"'{address}' is not an e-mail address.");
            }
        }
        Frequency = frequency;
        HourUtc = hourUtc;
        DayOfWeek = frequency == ReportFrequency.Weekly ? dayOfWeek : null;
        DayOfMonth = frequency == ReportFrequency.Monthly ? dayOfMonth : null;
        Recipients = Guard.Required(string.Join(';', addresses), "Recipients", 1000);
        NextRunAtUtc = ComputeNextRun(now);
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        if (isActive)
        {
            NextRunAtUtc = ComputeNextRun(now);
        }
    }

    public void RecordRun(bool succeeded, string? error, DateTimeOffset now)
    {
        LastRunAtUtc = now;
        LastRunSucceeded = succeeded;
        LastError = succeeded ? null : Guard.Optional(error, "Error", 1000);
        NextRunAtUtc = ComputeNextRun(now);
    }

    /// <summary>The first run time strictly after <paramref name="after"/>.</summary>
    public DateTimeOffset ComputeNextRun(DateTimeOffset after)
    {
        var utc = after.UtcDateTime;
        var candidate = new DateTimeOffset(utc.Year, utc.Month, utc.Day, HourUtc, 0, 0, TimeSpan.Zero);
        switch (Frequency)
        {
            case ReportFrequency.Daily:
                break;
            case ReportFrequency.Weekly:
                while (candidate.DayOfWeek != DayOfWeek)
                {
                    candidate = candidate.AddDays(1);
                }
                break;
            default:
                while (candidate.Day != DayOfMonth)
                {
                    candidate = candidate.AddDays(1);
                }
                break;
        }
        while (candidate <= after)
        {
            candidate = Frequency switch
            {
                ReportFrequency.Daily => candidate.AddDays(1),
                ReportFrequency.Weekly => candidate.AddDays(7),
                _ => candidate.AddMonths(1),
            };
        }
        return candidate;
    }

    private static bool IsPlausibleAddress(string address)
    {
        var at = address.IndexOf('@');
        return at > 0 && at == address.LastIndexOf('@') && at < address.Length - 3
            && address.IndexOf('.', at) > at + 1 && !address.Contains(' ') && address.Length <= 254;
    }
}
