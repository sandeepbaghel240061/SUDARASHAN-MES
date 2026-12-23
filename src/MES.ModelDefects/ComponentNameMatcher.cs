using MES.Domain.ModelDefects;

namespace MES.ModelDefects;

/// <summary>An item of the MES that a model part could stand for.</summary>
public sealed record MappingCandidate(ComponentTargetKind TargetKind, string Code, string Name);

/// <summary>
/// Compares the name of a model part with the codes and names of MES items and returns the best matches.
/// Names are compared in a simple, explainable way: upper-case words without punctuation; an identical name or
/// code scores 1.0, otherwise the score is the share of words the two have in common, with a bonus when one
/// name contains the other.
/// </summary>
public static class ComponentNameMatcher
{
    public const double DefaultMinimumScore = 0.5;

    public static IReadOnlyList<ComponentSuggestionDto> Suggest(
        string partName,
        IEnumerable<MappingCandidate> candidates,
        double minimumScore = DefaultMinimumScore,
        int maximumSuggestions = 3)
    {
        var partWords = Words(partName);
        if (partWords.Count == 0)
        {
            return [];
        }
        var partKey = string.Join(' ', partWords);
        var scored = new List<ComponentSuggestionDto>();
        foreach (var candidate in candidates)
        {
            var score = Math.Max(Score(partKey, partWords, candidate.Name), Score(partKey, partWords, candidate.Code));
            if (score >= minimumScore)
            {
                scored.Add(new ComponentSuggestionDto(partName, candidate.TargetKind, candidate.Code, candidate.Name, Math.Round(score, 2)));
            }
        }
        return scored
            .OrderByDescending(suggestion => suggestion.Score)
            .ThenBy(suggestion => suggestion.TargetKind)
            .ThenBy(suggestion => suggestion.TargetCode)
            .Take(maximumSuggestions)
            .ToList();
    }

    private static double Score(string partKey, IReadOnlyList<string> partWords, string candidateText)
    {
        var candidateWords = Words(candidateText);
        if (candidateWords.Count == 0)
        {
            return 0;
        }
        var candidateKey = string.Join(' ', candidateWords);
        if (candidateKey == partKey)
        {
            return 1.0;
        }
        var sharedWordCount = partWords.Intersect(candidateWords).Count();
        var unionWordCount = partWords.Union(candidateWords).Count();
        var overlap = (double)sharedWordCount / unionWordCount;
        var oneContainsTheOther = candidateKey.Contains(partKey, StringComparison.Ordinal)
            || partKey.Contains(candidateKey, StringComparison.Ordinal);
        var bonus = oneContainsTheOther && sharedWordCount > 0 ? 0.25 : 0;
        return Math.Min(overlap + bonus, 0.99);
    }

    private static List<string> Words(string text)
    {
        var cleaned = new string((text ?? string.Empty)
            .ToUpperInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : ' ')
            .ToArray());
        return cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
