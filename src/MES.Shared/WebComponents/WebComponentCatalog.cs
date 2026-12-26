namespace MES.Shared.WebComponents;

/// <summary>The kind of value an attribute of a web component takes.</summary>
public enum WebComponentAttributeKind
{
    Text = 1,
    Number = 2,
    Boolean = 3,
    Choice = 4,

    /// <summary>The name of another field of the same form, which receives an output of the component.</summary>
    FormField = 5,
}

/// <summary>One attribute a web component accepts, as it is offered to a person who designs a form.</summary>
public sealed record WebComponentAttributeDefinition(
    string Name,
    WebComponentAttributeKind Kind,
    string Description,
    bool IsRequired = false,
    string? DefaultValue = null,
    IReadOnlyList<string>? Choices = null,
    double? Minimum = null,
    double? Maximum = null);

/// <summary>A value the component hands back to the form it sits in (linked with a "link-" attribute).</summary>
public sealed record WebComponentOutputDefinition(string Name, string Description);

/// <summary>
/// A web component: a ready-made, configurable piece of screen that a form can contain. Its tag always contains a
/// hyphen (like every custom element), for example <c>mes-vqdt-3d</c>.
/// </summary>
public sealed record WebComponentDefinition(
    string Tag,
    string Name,
    string Description,
    IReadOnlyList<WebComponentAttributeDefinition> Attributes,
    IReadOnlyList<WebComponentOutputDefinition> Outputs)
{
    /// <summary>The prefix of the attributes that link an output to a form field.</summary>
    public const string LinkPrefix = "link-";

    /// <summary>The attributes of the component plus one "link-" attribute per output.</summary>
    public IReadOnlyList<WebComponentAttributeDefinition> AllAttributes { get; } =
    [
        .. Attributes,
        .. Outputs.Select(output => new WebComponentAttributeDefinition(
            LinkPrefix + output.Name,
            WebComponentAttributeKind.FormField,
            $"Link to output: the form field that receives {output.Description}.")),
    ];

    public WebComponentAttributeDefinition? FindAttribute(string name)
    {
        return AllAttributes.FirstOrDefault(attribute => string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>The web components the portal knows. A form field of kind Component refers to one of them by tag.</summary>
public static class WebComponentCatalog
{
    public const string QualityDefects3DTag = "mes-vqdt-3d";

    public static readonly WebComponentDefinition QualityDefects3D = new(
        QualityDefects3DTag,
        "Quality Defects Visualization 3D (VQDT 3D)",
        "Shows a 3D model, lets an inspector click the place of a defect and record it, colours the model by defects "
            + "(heat-map), lists the defects and ranks them in a Pareto chart.",
        [
            new("model", WebComponentAttributeKind.Text, "Code of the 3D model to show.", IsRequired: true),
            new("order", WebComponentAttributeKind.Text, "Production order number: new defects get it and the views show only its defects."),
            new("lot", WebComponentAttributeKind.Text, "Lot number: new defects get it and the views show only its defects."),
            new("serial", WebComponentAttributeKind.Text, "Serial number: new defects get it and the views show only its defects."),
            new("mode", WebComponentAttributeKind.Choice, "record: defects can be recorded; view: look only.", DefaultValue: "record", Choices: ["record", "view"]),
            new("tab", WebComponentAttributeKind.Choice, "The tab shown first.", DefaultValue: "record", Choices: ["record", "defects", "heat-map", "pareto"]),
            new("heat-map", WebComponentAttributeKind.Boolean, "Colour the model by defects from the start.", DefaultValue: "false"),
            new("metric", WebComponentAttributeKind.Choice, "What the heat-map counts.", DefaultValue: "count", Choices: ["count", "quantity", "severity"]),
            new("pareto-by", WebComponentAttributeKind.Choice, "What the Pareto chart groups by.", DefaultValue: "component", Choices: ["component", "defect-type", "reason"]),
            new("height", WebComponentAttributeKind.Number, "Height of the 3D view in pixels.", DefaultValue: "520", Minimum: 240, Maximum: 1200),
            new("language", WebComponentAttributeKind.Text, "Language of the texts (en, de, fr, es); the language of the person by default."),
        ],
        [
            new("part", "the name of the part that was clicked last"),
            new("defect", "the number of the defect that was recorded last"),
            new("defect-count", "the number of open defects of the model for the current filter"),
        ]);

    public static IReadOnlyList<WebComponentDefinition> All { get; } = [QualityDefects3D];

    public static WebComponentDefinition? Find(string? tag)
    {
        return All.FirstOrDefault(component => string.Equals(component.Tag, tag?.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
