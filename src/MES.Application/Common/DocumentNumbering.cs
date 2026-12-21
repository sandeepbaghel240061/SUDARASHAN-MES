using Microsoft.EntityFrameworkCore;

namespace MES.Application.Common;

/// <summary>Numbers of the form PREFIX-yyyy-00001 for business documents.</summary>
public static class DocumentNumbering
{
    /// <summary>
    /// Next number for the year of <paramref name="now"/>. Numbers added in this unit of work but not saved yet
    /// (<paramref name="pendingNumbers"/>) count too. The unique index on the number protects against races.
    /// </summary>
    public static async Task<string> NextAsync(
        string prefix,
        DateTimeOffset now,
        IQueryable<string> storedNumbers,
        IEnumerable<string> pendingNumbers,
        CancellationToken cancellationToken)
    {
        var stem = $"{prefix}-{now:yyyy}-";
        var numbersThisYear = await storedNumbers
            .Where(number => number.StartsWith(stem))
            .ToListAsync(cancellationToken);
        var highestNumber = 0;
        foreach (var number in numbersThisYear.Concat(pendingNumbers.ToList()))
        {
            if (!number.StartsWith(stem, StringComparison.Ordinal))
            {
                continue;
            }
            if (int.TryParse(number[stem.Length..], out var parsedNumber) && parsedNumber > highestNumber)
            {
                highestNumber = parsedNumber;
            }
        }
        return $"{stem}{highestNumber + 1:00000}";
    }
}
