using MES.Domain.Common;
using MES.Domain.Quality;

namespace MES.Domain.ReasonCodes;

/// <summary>
/// An entry of the shared reason catalog (for example "SCRAP-DIM" or "DT-TOOLCHANGE"). Every module that asks for
/// a reason uses this catalog, and the quality module reads it to raise nonconformances and to rank causes across
/// production, material, machines, maintenance and engineering.
/// <para>
/// Codes form a hierarchy (a parent groups its children, for example "Surface" → "Scratch"). A code is chosen
/// only in the contexts it lists. A retired code is not offered any more, but the events recorded with it keep it.
/// </para>
/// </summary>
public class ReasonCode : TenantEntity
{
    private const char ContextSeparator = ',';

    private readonly List<ReasonCodeTranslation> _translations = [];

    private ReasonCode() { }

    public ReasonCode(
        string code,
        string name,
        ReasonCategory category,
        IEnumerable<ReasonContext> contexts,
        Guid? parentId = null)
    {
        Code = Guard.Code(code, "Reason code");
        Category = category;
        ParentId = parentId;
        Update(name, category, contexts, null, DefectSeverity.Major, false, parentId);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public ReasonCategory Category { get; private set; }
    public Guid? ParentId { get; private set; }

    /// <summary>The contexts in which the code may be chosen, stored as a comma separated list of names.</summary>
    public string ContextList { get; private set; } = default!;

    /// <summary>Weight of the reason; used as the severity of a nonconformance raised from it.</summary>
    public DefectSeverity Severity { get; private set; }

    /// <summary>When true the person must also type a comment (for example the "Other" codes).</summary>
    public bool RequiresComment { get; private set; }

    public bool IsActive { get; private set; }
    public DateTimeOffset? RetiredAtUtc { get; private set; }

    /// <summary>What the quality module does when this reason is recorded.</summary>
    public ReasonQualityAction QualityAction { get; private set; }

    /// <summary>The defect code given to the nonconformance raised from this reason.</summary>
    public Guid? QualityDefectCodeId { get; private set; }

    /// <summary>The quality action only runs when the quantity of the event reaches this value (zero: always).</summary>
    public decimal QualityMinimumQuantity { get; private set; }

    public IReadOnlyCollection<ReasonCodeTranslation> Translations => _translations;

    public IReadOnlyList<ReasonContext> Contexts => ParseContexts(ContextList);

    public bool AppliesTo(ReasonContext context) => Contexts.Contains(context);

    public bool TriggersQualityAction(decimal? quantity)
    {
        if (QualityAction == ReasonQualityAction.None)
        {
            return false;
        }
        return QualityMinimumQuantity <= 0 || (quantity ?? 0) >= QualityMinimumQuantity;
    }

    public void Update(
        string name,
        ReasonCategory category,
        IEnumerable<ReasonContext> contexts,
        string? description,
        DefectSeverity severity,
        bool requiresComment,
        Guid? parentId)
    {
        Name = Guard.Required(name, "Name");
        Category = category;
        Description = Guard.Optional(description, "Description");
        Severity = severity;
        RequiresComment = requiresComment;
        var distinctContexts = contexts.Distinct().OrderBy(context => context).ToList();
        if (distinctContexts.Count == 0)
        {
            throw new DomainException("Choose at least one context in which the reason may be used.");
        }
        ContextList = string.Join(ContextSeparator, distinctContexts);
        if (parentId is not null && parentId == Id)
        {
            throw new DomainException("A reason code cannot be its own parent.");
        }
        ParentId = parentId;
    }

    public void SetQualityRule(ReasonQualityAction action, Guid? defectCodeId, decimal minimumQuantity)
    {
        QualityAction = action;
        QualityDefectCodeId = defectCodeId;
        QualityMinimumQuantity = Guard.NonNegative(minimumQuantity, "Minimum quantity");
    }

    public void Retire(DateTimeOffset now)
    {
        IsActive = false;
        RetiredAtUtc = now;
    }

    public void Reactivate()
    {
        IsActive = true;
        RetiredAtUtc = null;
    }

    /// <summary>Sets the name and description shown for a language (for example "de" or "hi-IN"); an empty name removes it.</summary>
    public void SetTranslation(string culture, string? name, string? description)
    {
        var normalizedCulture = ReasonCodeTranslation.NormalizeCulture(culture);
        var existing = _translations.FirstOrDefault(translation => translation.Culture == normalizedCulture);
        if (string.IsNullOrWhiteSpace(name))
        {
            if (existing is not null)
            {
                _translations.Remove(existing);
            }
            return;
        }
        if (existing is null)
        {
            _translations.Add(new ReasonCodeTranslation(Id, normalizedCulture, name, description));
        }
        else
        {
            existing.Change(name, description);
        }
    }

    /// <summary>The name in the given language, or the default name when there is no translation.</summary>
    public string NameFor(string? culture)
    {
        return TranslationFor(culture)?.Name ?? Name;
    }

    public string? DescriptionFor(string? culture)
    {
        return TranslationFor(culture)?.Description ?? Description;
    }

    private ReasonCodeTranslation? TranslationFor(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return null;
        }
        var wanted = ReasonCodeTranslation.NormalizeCulture(culture);
        var exact = _translations.FirstOrDefault(translation => translation.Culture == wanted);
        if (exact is not null)
        {
            return exact;
        }
        var language = wanted.Split('-')[0];
        return _translations.FirstOrDefault(translation => translation.Culture.Split('-')[0] == language);
    }

    private static List<ReasonContext> ParseContexts(string contextList)
    {
        var contexts = new List<ReasonContext>();
        foreach (var text in (contextList ?? string.Empty).Split(ContextSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            if (Enum.TryParse<ReasonContext>(text, out var context))
            {
                contexts.Add(context);
            }
        }
        return contexts;
    }
}

/// <summary>The name and description of a reason code in one language.</summary>
public class ReasonCodeTranslation : Entity
{
    private ReasonCodeTranslation() { }

    internal ReasonCodeTranslation(Guid reasonCodeId, string culture, string name, string? description)
    {
        ReasonCodeId = reasonCodeId;
        Culture = culture;
        Change(name, description);
    }

    public Guid ReasonCodeId { get; private set; }
    public string Culture { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }

    internal void Change(string name, string? description)
    {
        Name = Guard.Required(name, "Translated name");
        Description = Guard.Optional(description, "Translated description");
    }

    internal static string NormalizeCulture(string culture)
    {
        var trimmed = (culture ?? string.Empty).Trim();
        if (trimmed.Length < 2 || trimmed.Length > 10 || trimmed.Any(character => !char.IsLetter(character) && character != '-'))
        {
            throw new DomainException($"Language '{culture}' is invalid. Use a code such as 'de' or 'hi-IN'.");
        }
        return trimmed;
    }
}
