using System.Text.RegularExpressions;

namespace MES.Shared.WebComponents;

public enum WebComponentIssueSeverity
{
    /// <summary>The component cannot be shown: the form is not saved.</summary>
    Error = 1,

    /// <summary>The component works, but something looks wrong (for example an attribute that is not used).</summary>
    Warning = 2,
}

public sealed record WebComponentIssue(WebComponentIssueSeverity Severity, string Message);

/// <summary>The outcome of reading the markup of a component.</summary>
public sealed record WebComponentCheck(
    WebComponentDefinition? Component,
    string Tag,
    IReadOnlyDictionary<string, string> Attributes,
    IReadOnlyList<WebComponentIssue> Issues)
{
    public bool HasErrors => Issues.Any(issue => issue.Severity == WebComponentIssueSeverity.Error);

    public IEnumerable<WebComponentIssue> Errors => Issues.Where(issue => issue.Severity == WebComponentIssueSeverity.Error);

    /// <summary>The value of an attribute: the one written, or the default of the component.</summary>
    public string? ValueOf(string attributeName)
    {
        if (Attributes.TryGetValue(attributeName, out var written))
        {
            return written;
        }
        return Component?.FindAttribute(attributeName)?.DefaultValue;
    }
}

/// <summary>
/// Reads and checks the markup of one web component, for example
/// <c>&lt;mes-defects-3d model="PUMP-3D" order="PO-1001" heat-map&gt;&lt;/mes-defects-3d&gt;</c>.
/// A tag that does not exist is an error; an attribute that does not exist is only a warning.
/// </summary>
public static partial class WebComponentMarkup
{
    [GeneratedRegex(@"^<\s*(?<tag>[A-Za-z][A-Za-z0-9\-]*)(?<attributes>(?:\s+[^<>]*?)?)\s*(?<selfClose>/)?>(?<rest>.*)$", RegexOptions.Singleline)]
    private static partial Regex ElementPattern();

    [GeneratedRegex(@"(?<name>[A-Za-z][A-Za-z0-9\-]*)(?:\s*=\s*(?:""(?<doubleQuoted>[^""]*)""|'(?<singleQuoted>[^']*)'|(?<bare>[^\s""'=<>`]+)))?")]
    private static partial Regex AttributePattern();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]{0,49}$")]
    private static partial Regex FieldNamePattern();

    private const int MaximumLength = 2000;

    public static WebComponentCheck Check(string? markup)
    {
        var issues = new List<WebComponentIssue>();
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var text = (markup ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            issues.Add(Error("Enter the web component, for example <mes-defects-3d model=\"CODE\">."));
            return new WebComponentCheck(null, string.Empty, attributes, issues);
        }
        if (text.Length > MaximumLength)
        {
            issues.Add(Error($"The markup is longer than {MaximumLength} characters."));
            return new WebComponentCheck(null, string.Empty, attributes, issues);
        }
        var match = ElementPattern().Match(text);
        if (!match.Success)
        {
            issues.Add(Error("The markup must be one tag that starts with < and ends with >, for example <mes-defects-3d model=\"CODE\">."));
            return new WebComponentCheck(null, string.Empty, attributes, issues);
        }

        var tag = match.Groups["tag"].Value.ToLowerInvariant();
        if (!tag.Contains('-'))
        {
            issues.Add(Error($"'{tag}' is not a web component: the tag of a web component contains a hyphen."));
        }
        var component = WebComponentCatalog.Find(tag);
        if (component is null && tag.Contains('-'))
        {
            issues.Add(Error($"The web component '{tag}' does not exist."));
        }

        foreach (Match attributeMatch in AttributePattern().Matches(match.Groups["attributes"].Value))
        {
            var attributeName = attributeMatch.Groups["name"].Value.ToLowerInvariant();
            var attributeValue = attributeMatch.Groups["doubleQuoted"].Success ? attributeMatch.Groups["doubleQuoted"].Value
                : attributeMatch.Groups["singleQuoted"].Success ? attributeMatch.Groups["singleQuoted"].Value
                : attributeMatch.Groups["bare"].Success ? attributeMatch.Groups["bare"].Value
                : "true";
            if (!attributes.TryAdd(attributeName, attributeValue))
            {
                issues.Add(Warning($"The attribute '{attributeName}' is written twice; the first one is used."));
            }
        }

        var rest = match.Groups["rest"].Value.Trim();
        var closingTag = $"</{tag}>";
        var restIsAllowed = rest.Length == 0
            || (!match.Groups["selfClose"].Success && string.Equals(rest, closingTag, StringComparison.OrdinalIgnoreCase));
        if (!restIsAllowed)
        {
            issues.Add(Error("A field holds one web component: remove the text after the tag."));
        }

        if (component is not null)
        {
            CheckAttributes(component, attributes, issues);
        }
        return new WebComponentCheck(component, tag, attributes, issues);
    }

    private static void CheckAttributes(
        WebComponentDefinition component,
        Dictionary<string, string> attributes,
        List<WebComponentIssue> issues)
    {
        foreach (var (attributeName, attributeValue) in attributes)
        {
            var definition = component.FindAttribute(attributeName);
            if (definition is null)
            {
                issues.Add(Warning($"'{attributeName}' is not an attribute of {component.Tag}; it is ignored."));
                continue;
            }
            CheckValue(definition, attributeValue, issues);
        }
        foreach (var definition in component.AllAttributes.Where(definition => definition.IsRequired))
        {
            if (!attributes.TryGetValue(definition.Name, out var value) || string.IsNullOrWhiteSpace(value))
            {
                issues.Add(Error($"The attribute '{definition.Name}' is required: {definition.Description}"));
            }
        }
    }

    private static void CheckValue(WebComponentAttributeDefinition definition, string value, List<WebComponentIssue> issues)
    {
        switch (definition.Kind)
        {
            case WebComponentAttributeKind.Boolean:
                if (value is not ("true" or "false"))
                {
                    issues.Add(Error($"'{definition.Name}' must be true or false."));
                }
                break;
            case WebComponentAttributeKind.Choice:
                if (definition.Choices is not null && !definition.Choices.Contains(value, StringComparer.OrdinalIgnoreCase))
                {
                    issues.Add(Error($"'{definition.Name}' must be one of: {string.Join(", ", definition.Choices)}."));
                }
                break;
            case WebComponentAttributeKind.Number:
                if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number))
                {
                    issues.Add(Error($"'{definition.Name}' must be a number."));
                }
                else if ((definition.Minimum is { } minimum && number < minimum) || (definition.Maximum is { } maximum && number > maximum))
                {
                    issues.Add(Error($"'{definition.Name}' must be between {definition.Minimum} and {definition.Maximum}."));
                }
                break;
            case WebComponentAttributeKind.FormField:
                if (!FieldNamePattern().IsMatch(value))
                {
                    issues.Add(Error($"'{definition.Name}' must be the name of a field of the form (letters, digits and _)."));
                }
                break;
            default:
                if (value.Length > 200)
                {
                    issues.Add(Error($"'{definition.Name}' is longer than 200 characters."));
                }
                break;
        }
    }

    /// <summary>The names of the form fields that the markup links outputs to.</summary>
    public static IReadOnlyList<(string Output, string FieldName)> OutputLinks(WebComponentCheck check)
    {
        if (check.Component is null)
        {
            return [];
        }
        return check.Component.Outputs
            .Where(output => check.Attributes.TryGetValue(WebComponentDefinition.LinkPrefix + output.Name, out var fieldName)
                && !string.IsNullOrWhiteSpace(fieldName))
            .Select(output => (output.Name, check.Attributes[WebComponentDefinition.LinkPrefix + output.Name]))
            .ToList();
    }

    /// <summary>
    /// What to offer while someone writes the markup (the "IntelliSense" of the form designer): with only "&lt;" typed,
    /// the web components; inside a tag, the attributes not written yet.
    /// </summary>
    public static IReadOnlyList<WebComponentSuggestion> Suggest(string? markup)
    {
        var text = (markup ?? string.Empty).TrimStart();
        if (text.Length == 0 || text == "<")
        {
            return WebComponentCatalog.All
                .Select(component => new WebComponentSuggestion(component.Tag, $"<{component.Tag} ", component.Name))
                .ToList();
        }
        var check = Check(markup);
        if (check.Component is null)
        {
            return text.StartsWith('<') && !text.Contains(' ')
                ? WebComponentCatalog.All
                    .Where(component => component.Tag.StartsWith(text.TrimStart('<'), StringComparison.OrdinalIgnoreCase))
                    .Select(component => new WebComponentSuggestion(component.Tag, $"<{component.Tag} ", component.Name))
                    .ToList()
                : [];
        }
        return check.Component.AllAttributes
            .Where(attribute => !check.Attributes.ContainsKey(attribute.Name))
            .Select(attribute => new WebComponentSuggestion(
                attribute.Name,
                attribute.Kind == WebComponentAttributeKind.Boolean ? attribute.Name : $"{attribute.Name}=\"{attribute.DefaultValue}\"",
                attribute.Description + (attribute.IsRequired ? " (required)" : "")))
            .ToList();
    }

    private static WebComponentIssue Error(string message) => new(WebComponentIssueSeverity.Error, message);

    private static WebComponentIssue Warning(string message) => new(WebComponentIssueSeverity.Warning, message);
}

/// <summary>A suggestion for the designer: what to show, what to insert and a short description.</summary>
public sealed record WebComponentSuggestion(string Label, string InsertText, string Description);
