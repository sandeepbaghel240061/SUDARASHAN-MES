using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Domain.Common;
using MES.Domain.ProcessEngine;

namespace MES.ProcessEngine.Custom;

// The definition bodies of the four kinds of custom item. They are stored as JSON in CustomDefinition.DraftJson /
// PublishedJson and checked by CustomValidation before a draft is saved.

/// <summary>A column of a custom table.</summary>
public sealed class CustomColumn
{
    public string Name { get; set; } = string.Empty;
    public string? Label { get; set; }
    public ProcessVariableType Type { get; set; } = ProcessVariableType.Text;
    public bool IsRequired { get; set; }
    /// <summary>No two rows may have the same value (checked when a row is added or changed).</summary>
    public bool IsUnique { get; set; }
    /// <summary>Used when a new row gives no value, written as text.</summary>
    public string? DefaultValue { get; set; }
    /// <summary>Text columns only.</summary>
    public int? MaximumLength { get; set; }
}

public sealed class CustomTableBody
{
    public List<CustomColumn> Columns { get; set; } = [];
}

public sealed class CustomParameter
{
    public string Name { get; set; } = string.Empty;
    public ProcessVariableType Type { get; set; } = ProcessVariableType.Text;
}

/// <summary>A worked example of a function: given arguments, the expected result. Examples are checked when the function is published.</summary>
public sealed class CustomFunctionExample
{
    public string Name { get; set; } = string.Empty;
    public Dictionary<string, string> Arguments { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string Expected { get; set; } = string.Empty;
}

public sealed class CustomFunctionBody
{
    public List<CustomParameter> Parameters { get; set; } = [];
    /// <summary>One expression of the safe expression language over the parameters.</summary>
    public string Expression { get; set; } = string.Empty;
    public List<CustomFunctionExample> Examples { get; set; } = [];
}

/// <summary>A setting of a custom operation, shown in the designer when the step is selected.</summary>
public sealed class CustomSetting
{
    public string Name { get; set; } = string.Empty;
    public string? Label { get; set; }
    /// <summary>Text, Template, Expression, Number, Boolean, Choice, Variable or MultilineText (see ActivitySettingKind).</summary>
    public string Kind { get; set; } = "Text";
    public bool IsRequired { get; set; }
    public string? Help { get; set; }
    public List<string> Choices { get; set; } = [];
    public string? DefaultValue { get; set; }
}

public enum CustomActionType
{
    /// <summary>Assignments: one "variable = expression" per line.</summary>
    SetVariables = 1,
    /// <summary>Adds a row to a custom table. Target: table code. Assignments: "column = expression".</summary>
    TableInsert = 2,
    /// <summary>Changes the rows that match. Target: table code. Where: "column = expression". Assignments: "column = expression".</summary>
    TableUpdate = 3,
    /// <summary>Reads the first matching row. Where: "column = expression". Assignments: "variable = column". Result variable: number of matches.</summary>
    TableFind = 4,
    /// <summary>Calls a function. Target: function code. Assignments: "parameter = expression". Result variable: the value.</summary>
    CallFunction = 5,
    /// <summary>Fails the step with the message (use a condition).</summary>
    Fail = 6,
}

public sealed class CustomAction
{
    public CustomActionType Type { get; set; } = CustomActionType.SetVariables;
    /// <summary>The action only runs when this expression is true (empty: always).</summary>
    public string? Condition { get; set; }
    public string? Target { get; set; }
    public string? Assignments { get; set; }
    public string? Where { get; set; }
    public string? ResultVariable { get; set; }
    public string? Message { get; set; }
}

public sealed class CustomOperationBody
{
    public string? Category { get; set; }
    public List<CustomSetting> Settings { get; set; } = [];
    /// <summary>The outcomes connections can be bound to. At least one.</summary>
    public List<string> Outcomes { get; set; } = ["done"];
    public List<CustomAction> Actions { get; set; } = [];
    /// <summary>An expression whose text value picks the outcome; empty: the first outcome.</summary>
    public string? OutcomeExpression { get; set; }
}

public sealed class CustomFormField
{
    public string Name { get; set; } = string.Empty;
    public string? Label { get; set; }
    /// <summary>Text, MultilineText, Number, Boolean, DateTime, Choice, ReasonCode (a code of the shared reason catalog) or Component (a web component such as mes-defects-3d).</summary>
    public string Kind { get; set; } = "Text";
    /// <summary>ReasonCode fields only: the category of the shared reason catalog the person chooses from (default Defect).</summary>
    public string? ReasonCategory { get; set; }
    /// <summary>Filled in when the form is shown (for ReasonCode fields: the name of each code); not stored in the definition.</summary>
    public Dictionary<string, string>? Labels { get; set; }
    public bool IsRequired { get; set; }
    public List<string> Choices { get; set; } = [];
    public string? DefaultValue { get; set; }
    public string? Help { get; set; }
    /// <summary>
    /// Component fields only: the markup of the web component, for example
    /// &lt;mes-defects-3d model="PUMP-3D" link-defect="LastDefect"&gt;. A component field has no value of its own;
    /// it writes outputs into other fields of the form (the "link-" attributes).
    /// </summary>
    public string? ComponentMarkup { get; set; }
}

public enum CustomFormSubmitKind
{
    /// <summary>The values are only checked and returned.</summary>
    None = 0,
    /// <summary>A row is added to a custom table; field names are column names.</summary>
    Table = 1,
    /// <summary>A process is started; field names are input variable names.</summary>
    Process = 2,
}

public sealed class CustomFormBody
{
    public List<CustomFormField> Fields { get; set; } = [];
    public CustomFormSubmitKind SubmitKind { get; set; }
    /// <summary>The table code or the process code.</summary>
    public string? SubmitTarget { get; set; }
    public string? SuccessMessage { get; set; }
}

/// <summary>Reads and writes definition bodies as JSON.</summary>
public static class CustomJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Write<TBody>(TBody body) => JsonSerializer.Serialize(body, Options);

    public static TBody Read<TBody>(string json) where TBody : new()
    {
        try
        {
            return JsonSerializer.Deserialize<TBody>(json, Options) ?? new TBody();
        }
        catch (JsonException exception)
        {
            throw new DomainException($"The definition is not valid JSON: {exception.Message}");
        }
    }
}
