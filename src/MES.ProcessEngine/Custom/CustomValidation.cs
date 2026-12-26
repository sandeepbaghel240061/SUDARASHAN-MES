using System.Text.RegularExpressions;
using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;

namespace MES.ProcessEngine.Custom;

/// <summary>
/// Checks the definition of a custom item when a draft is saved, and converts and checks the values of table rows
/// and function arguments. Everything a developer can build runs in the safe expression language, so there is no
/// code to sandbox: the limits below keep a definition small enough to review and cheap to run.
/// </summary>
public static partial class CustomValidation
{
    /// <summary>Settings of a custom operation are stored on the process step under this prefix, for example arg.orderNo.</summary>
    public const string OperationArgumentPrefix = "arg.";
    public const int MaximumColumns = 100;
    public const int MaximumParameters = 20;
    public const int MaximumSettings = 30;
    public const int MaximumActions = 25;
    public const int MaximumFields = 60;
    public const int MaximumExamples = 50;

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{0,49}$")]
    private static partial Regex NamePattern();

    private static readonly string[] OperationSettingKinds =
        ["Text", "Template", "Expression", "Number", "Boolean", "Choice", "Variable", "MultilineText"];

    private static readonly string[] FormFieldKinds = ["Text", "MultilineText", "Number", "Boolean", "DateTime", "Choice", "ReasonCode", "Component"];

    public static bool IsValidIdentifier(string? name) => name is not null && NamePattern().IsMatch(name);

    /// <summary>Parses the body of a kind, checks it and returns it in the canonical JSON form.</summary>
    public static string Normalize(CustomKind kind, string bodyJson)
    {
        switch (kind)
        {
            case CustomKind.Table:
                var table = CustomJson.Read<CustomTableBody>(bodyJson);
                ValidateTable(table);
                return CustomJson.Write(table);
            case CustomKind.Function:
                var function = CustomJson.Read<CustomFunctionBody>(bodyJson);
                ValidateFunction(function);
                return CustomJson.Write(function);
            case CustomKind.Operation:
                var operation = CustomJson.Read<CustomOperationBody>(bodyJson);
                ValidateOperation(operation);
                return CustomJson.Write(operation);
            case CustomKind.Form:
                var form = CustomJson.Read<CustomFormBody>(bodyJson);
                ValidateForm(form);
                return CustomJson.Write(form);
            case CustomKind.Project:
                var project = CustomJson.Read<Projects.CustomProjectBody>(bodyJson);
                Projects.ProjectValidation.Validate(project);
                return CustomJson.Write(project);
            default:
                throw new DomainException($"Unknown kind {kind}.");
        }
    }

    // ---- tables ---------------------------------------------------------------------------------

    public static void ValidateTable(CustomTableBody body)
    {
        if (body.Columns.Count is 0 or > MaximumColumns)
        {
            throw new DomainException($"A table needs 1 to {MaximumColumns} columns.");
        }
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in body.Columns)
        {
            RequireName(column.Name, "Column name");
            if (!seenNames.Add(column.Name))
            {
                throw new DomainException($"Column '{column.Name}' is used twice.");
            }
            if (column.MaximumLength is { } maximumLength && (column.Type != ProcessVariableType.Text || maximumLength is < 1 or > 4000))
            {
                throw new DomainException($"Column '{column.Name}': a maximum length (1-4000) is only for text columns.");
            }
            if (!string.IsNullOrWhiteSpace(column.DefaultValue) && !ProcessVariables.TryConvert(column.DefaultValue, column.Type, out _))
            {
                throw new DomainException($"Column '{column.Name}': the default '{column.DefaultValue}' is not a valid {column.Type}.");
            }
        }
    }

    /// <summary>
    /// Published columns cannot be removed or change type while the table has rows, and a new required column needs
    /// a default value so the existing rows stay valid.
    /// </summary>
    public static void CheckTableChangeKeepsRows(CustomTableBody published, CustomTableBody draft)
    {
        foreach (var publishedColumn in published.Columns)
        {
            var draftColumn = draft.Columns.FirstOrDefault(column => string.Equals(column.Name, publishedColumn.Name, StringComparison.OrdinalIgnoreCase));
            if (draftColumn is null)
            {
                throw new DomainException($"Column '{publishedColumn.Name}' cannot be removed: the table has rows. Archive or delete the rows first.");
            }
            if (draftColumn.Type != publishedColumn.Type)
            {
                throw new DomainException($"Column '{publishedColumn.Name}' cannot change its type from {publishedColumn.Type} to {draftColumn.Type}: the table has rows.");
            }
        }
        foreach (var draftColumn in draft.Columns)
        {
            var isNew = !published.Columns.Any(column => string.Equals(column.Name, draftColumn.Name, StringComparison.OrdinalIgnoreCase));
            if (isNew && draftColumn.IsRequired && string.IsNullOrWhiteSpace(draftColumn.DefaultValue))
            {
                throw new DomainException($"New required column '{draftColumn.Name}' needs a default value because the table has rows.");
            }
        }
    }

    /// <summary>
    /// Converts the given values to the column types and checks required columns and lengths. Missing columns get
    /// their default when <paramref name="applyDefaults"/> is set (new rows).
    /// </summary>
    public static Dictionary<string, object?> ConvertRow(
        CustomTableBody table,
        IReadOnlyDictionary<string, object?> givenValues,
        bool applyDefaults)
    {
        foreach (var givenName in givenValues.Keys)
        {
            if (!table.Columns.Any(column => string.Equals(column.Name, givenName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DomainException($"The table has no column '{givenName}'.");
            }
        }
        var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in table.Columns)
        {
            object? value = null;
            var hasGivenValue = givenValues.TryGetValue(column.Name, out var givenValue);
            if (hasGivenValue)
            {
                value = ProcessVariables.Coerce(column.Name, givenValue, column.Type);
                if (value is string text && text.Length == 0)
                {
                    value = null;
                }
            }
            if (value is null && applyDefaults && !string.IsNullOrWhiteSpace(column.DefaultValue))
            {
                ProcessVariables.TryConvert(column.DefaultValue, column.Type, out value);
            }
            if (value is null && column.IsRequired)
            {
                throw new DomainException($"Column '{column.Name}' is required.");
            }
            if (value is string textValue && textValue.Length > (column.MaximumLength ?? ProcessVariables.MaximumTextLength))
            {
                throw new DomainException($"Column '{column.Name}' is longer than {column.MaximumLength ?? ProcessVariables.MaximumTextLength} characters.");
            }
            row[column.Name] = value;
        }
        return row;
    }

    // ---- functions ------------------------------------------------------------------------------

    public static void ValidateFunction(CustomFunctionBody body)
    {
        if (body.Parameters.Count > MaximumParameters)
        {
            throw new DomainException($"A function can have at most {MaximumParameters} parameters.");
        }
        var parameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in body.Parameters)
        {
            RequireName(parameter.Name, "Parameter name");
            if (!parameterNames.Add(parameter.Name))
            {
                throw new DomainException($"Parameter '{parameter.Name}' is used twice.");
            }
        }
        if (string.IsNullOrWhiteSpace(body.Expression))
        {
            throw new DomainException("A function needs an expression.");
        }
        var expression = ExpressionParser.Parse(body.Expression);
        foreach (var variableName in ExpressionParser.VariablesOf(expression))
        {
            if (!parameterNames.Contains(variableName))
            {
                throw new DomainException($"The expression uses '{variableName}', which is not a parameter. A function only sees its parameters.");
            }
        }
        if (body.Examples.Count > MaximumExamples)
        {
            throw new DomainException($"A function can have at most {MaximumExamples} examples.");
        }
    }

    /// <summary>Runs a function on arguments given as text or values; used by operations, examples and the test button.</summary>
    public static object? RunFunction(CustomFunctionBody body, IReadOnlyDictionary<string, object?> arguments, DateTimeOffset now)
    {
        var scope = new ExpressionScope(now);
        foreach (var parameter in body.Parameters)
        {
            arguments.TryGetValue(parameter.Name, out var argument);
            scope.Set(parameter.Name, ProcessVariables.Coerce(parameter.Name, argument, parameter.Type));
        }
        return ExpressionEvaluator.Evaluate(body.Expression, scope);
    }

    /// <summary>Runs every example; returns one message per failing example.</summary>
    public static IReadOnlyList<string> CheckExamples(CustomFunctionBody body, DateTimeOffset now)
    {
        var failures = new List<string>();
        foreach (var example in body.Examples)
        {
            try
            {
                var arguments = example.Arguments.ToDictionary(pair => pair.Key, pair => (object?)pair.Value, StringComparer.OrdinalIgnoreCase);
                var result = ExpressionValues.AsText(RunFunction(body, arguments, now));
                if (!string.Equals(result, example.Expected, StringComparison.OrdinalIgnoreCase))
                {
                    failures.Add($"Example '{example.Name}': expected '{example.Expected}' but got '{result}'.");
                }
            }
            catch (DomainException exception)
            {
                failures.Add($"Example '{example.Name}' failed: {exception.Message}");
            }
        }
        return failures;
    }

    // ---- operations -----------------------------------------------------------------------------

    public static void ValidateOperation(CustomOperationBody body)
    {
        if (body.Settings.Count > MaximumSettings)
        {
            throw new DomainException($"An operation can have at most {MaximumSettings} settings.");
        }
        var settingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var setting in body.Settings)
        {
            RequireName(setting.Name, "Setting name");
            if (!settingNames.Add(setting.Name))
            {
                throw new DomainException($"Setting '{setting.Name}' is used twice.");
            }
            if (!OperationSettingKinds.Contains(setting.Kind, StringComparer.OrdinalIgnoreCase))
            {
                throw new DomainException($"Setting '{setting.Name}': kind '{setting.Kind}' is unknown (use {string.Join(", ", OperationSettingKinds)}).");
            }
            if (setting.Kind.Equals("Choice", StringComparison.OrdinalIgnoreCase) && setting.Choices.Count == 0)
            {
                throw new DomainException($"Setting '{setting.Name}' is a choice and needs at least one choice.");
            }
        }
        if (body.Outcomes.Count is 0 or > 20 || body.Outcomes.Any(string.IsNullOrWhiteSpace) || body.Outcomes.Distinct(StringComparer.OrdinalIgnoreCase).Count() != body.Outcomes.Count)
        {
            throw new DomainException("An operation needs 1 to 20 different outcomes.");
        }
        if (body.Actions.Count > MaximumActions)
        {
            throw new DomainException($"An operation can have at most {MaximumActions} actions.");
        }
        var actionNumber = 0;
        foreach (var action in body.Actions)
        {
            actionNumber++;
            ValidateAction(action, actionNumber);
        }
        if (!string.IsNullOrWhiteSpace(body.OutcomeExpression))
        {
            CheckExpression(body.OutcomeExpression, "outcome expression");
        }
    }

    private static void ValidateAction(CustomAction action, int actionNumber)
    {
        var label = $"Action {actionNumber} ({action.Type})";
        if (!string.IsNullOrWhiteSpace(action.Condition))
        {
            CheckExpression(action.Condition, $"{label}: condition");
        }
        switch (action.Type)
        {
            case CustomActionType.SetVariables:
                foreach (var (name, expression) in ParseAssignments(action.Assignments, label))
                {
                    if (!ProcessVariables.IsValidName(name) || ProcessVariables.IsReserved(name))
                    {
                        throw new DomainException($"{label}: '{name}' is not a variable name that can be written.");
                    }
                    CheckExpression(expression, label);
                }
                break;
            case CustomActionType.TableInsert:
                RequireTarget(action, label, "table");
                RequireAssignments(action, label);
                CheckAssignmentExpressions(action.Assignments, label);
                break;
            case CustomActionType.TableUpdate:
                RequireTarget(action, label, "table");
                RequireAssignments(action, label);
                CheckAssignmentExpressions(action.Assignments, label);
                CheckAssignmentExpressions(action.Where, label);
                break;
            case CustomActionType.TableFind:
                RequireTarget(action, label, "table");
                CheckAssignmentExpressions(action.Where, label);
                foreach (var (variableName, _) in ParseAssignments(action.Assignments, label))
                {
                    if (!ProcessVariables.IsValidName(variableName) || ProcessVariables.IsReserved(variableName))
                    {
                        throw new DomainException($"{label}: '{variableName}' is not a variable name that can be written.");
                    }
                }
                break;
            case CustomActionType.CallFunction:
                RequireTarget(action, label, "function");
                CheckAssignmentExpressions(action.Assignments, label);
                break;
            case CustomActionType.Fail:
                if (string.IsNullOrWhiteSpace(action.Message))
                {
                    throw new DomainException($"{label}: a message is needed.");
                }
                break;
        }
        if (!string.IsNullOrWhiteSpace(action.ResultVariable) && (!ProcessVariables.IsValidName(action.ResultVariable) || ProcessVariables.IsReserved(action.ResultVariable)))
        {
            throw new DomainException($"{label}: '{action.ResultVariable}' is not a variable name that can be written.");
        }
    }

    private static void RequireTarget(CustomAction action, string label, string what)
    {
        if (string.IsNullOrWhiteSpace(action.Target))
        {
            throw new DomainException($"{label}: the {what} code is needed.");
        }
        Guard.Code(action.Target, $"{label}: {what} code");
    }

    private static void RequireAssignments(CustomAction action, string label)
    {
        if (ParseAssignments(action.Assignments, label).Count == 0)
        {
            throw new DomainException($"{label}: at least one assignment is needed.");
        }
    }

    private static void CheckAssignmentExpressions(string? text, string label)
    {
        foreach (var (_, expression) in ParseAssignments(text, label))
        {
            CheckExpression(expression, label);
        }
    }

    private static void CheckExpression(string expression, string label)
    {
        if (ExpressionParser.SyntaxError(expression) is { } syntaxError)
        {
            throw new DomainException($"{label}: {syntaxError}");
        }
    }

    /// <summary>Splits "name = text" lines (blank lines and lines starting with // are skipped).</summary>
    public static List<(string Name, string Value)> ParseAssignments(string? text, string label)
    {
        var assignments = new List<(string Name, string Value)>();
        foreach (var line in (text ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }
            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0 || separatorIndex == line.Length - 1)
            {
                throw new DomainException($"{label}: '{line}' needs the form name = value.");
            }
            assignments.Add((line[..separatorIndex].Trim(), line[(separatorIndex + 1)..].Trim()));
        }
        return assignments;
    }

    // ---- forms ----------------------------------------------------------------------------------

    /// <summary>
    /// A Component field holds the markup of a web component. A tag or value that cannot work is an error; an
    /// attribute the component does not know is only a warning and is accepted. Linked outputs must name another
    /// field of the form that can hold the value.
    /// </summary>
    private static void ValidateComponentField(CustomFormField field, CustomFormBody body)
    {
        field.IsRequired = false;
        field.DefaultValue = null;
        field.Choices = [];
        field.Labels = null;
        var check = MES.Shared.WebComponents.WebComponentMarkup.Check(field.ComponentMarkup);
        if (check.HasErrors)
        {
            throw new DomainException($"Field '{field.Name}': {string.Join(" ", check.Errors.Select(issue => issue.Message))}");
        }
        field.ComponentMarkup = field.ComponentMarkup!.Trim();
        foreach (var (output, linkedFieldName) in MES.Shared.WebComponents.WebComponentMarkup.OutputLinks(check))
        {
            var linkedField = body.Fields.FirstOrDefault(other => string.Equals(other.Name, linkedFieldName, StringComparison.OrdinalIgnoreCase));
            if (linkedField is null)
            {
                throw new DomainException($"Field '{field.Name}': link-{output} names '{linkedFieldName}', which is not a field of the form.");
            }
            var linkedKind = linkedField.Kind;
            var canHoldValue = linkedKind.Equals("Text", StringComparison.OrdinalIgnoreCase)
                || linkedKind.Equals("MultilineText", StringComparison.OrdinalIgnoreCase)
                || (linkedKind.Equals("Number", StringComparison.OrdinalIgnoreCase) && output == "defect-count");
            if (!canHoldValue)
            {
                throw new DomainException($"Field '{field.Name}': link-{output} needs a {(output == "defect-count" ? "Text or Number" : "Text")} field, but '{linkedField.Name}' is {linkedKind}.");
            }
        }
    }

    public static void ValidateForm(CustomFormBody body)
    {
        if (body.Fields.Count is 0 or > MaximumFields)
        {
            throw new DomainException($"A form needs 1 to {MaximumFields} fields.");
        }
        var fieldNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in body.Fields)
        {
            RequireName(field.Name, "Field name");
            if (!fieldNames.Add(field.Name))
            {
                throw new DomainException($"Field '{field.Name}' is used twice.");
            }
            if (!FormFieldKinds.Contains(field.Kind, StringComparer.OrdinalIgnoreCase))
            {
                throw new DomainException($"Field '{field.Name}': kind '{field.Kind}' is unknown (use {string.Join(", ", FormFieldKinds)}).");
            }
            if (field.Kind.Equals("ReasonCode", StringComparison.OrdinalIgnoreCase))
            {
                field.ReasonCategory = ReasonCategoryOf(field).ToString();
                field.Choices = [];
                field.Labels = null;
            }
            if (field.Kind.Equals("Component", StringComparison.OrdinalIgnoreCase))
            {
                ValidateComponentField(field, body);
            }
            else
            {
                field.ComponentMarkup = null;
            }
            if (field.Kind.Equals("Choice", StringComparison.OrdinalIgnoreCase) && field.Choices.Count == 0)
            {
                throw new DomainException($"Field '{field.Name}' is a choice and needs at least one choice.");
            }
        }
        if (body.SubmitKind != CustomFormSubmitKind.None)
        {
            if (string.IsNullOrWhiteSpace(body.SubmitTarget))
            {
                throw new DomainException($"The form saves to a {body.SubmitKind.ToString().ToLowerInvariant()}: give its code.");
            }
            Guard.Code(body.SubmitTarget, "Submit target");
        }
    }

    /// <summary>The category of the shared reason catalog a ReasonCode field chooses from.</summary>
    public static MES.Domain.ReasonCodes.ReasonCategory ReasonCategoryOf(CustomFormField field)
    {
        if (string.IsNullOrWhiteSpace(field.ReasonCategory))
        {
            return MES.Domain.ReasonCodes.ReasonCategory.Defect;
        }
        if (!Enum.TryParse<MES.Domain.ReasonCodes.ReasonCategory>(field.ReasonCategory, ignoreCase: true, out var category))
        {
            throw new DomainException($"Field '{field.Name}': reason category '{field.ReasonCategory}' is unknown.");
        }
        return category;
    }

    /// <summary>The value type a form field produces.</summary>
    public static ProcessVariableType TypeOfField(CustomFormField field)
    {
        return field.Kind.ToLowerInvariant() switch
        {
            "number" => ProcessVariableType.Number,
            "boolean" => ProcessVariableType.Boolean,
            "datetime" => ProcessVariableType.DateTime,
            _ => ProcessVariableType.Text,
        };
    }

    private static void RequireName(string? name, string what)
    {
        if (!IsValidIdentifier(name))
        {
            throw new DomainException($"{what} '{name}' is invalid: start with a letter, then letters, digits or '_' (up to 50 characters).");
        }
    }
}
