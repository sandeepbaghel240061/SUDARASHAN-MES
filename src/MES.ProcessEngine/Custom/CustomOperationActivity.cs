using System.Text;
using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.ProcessEngine.Activities;

namespace MES.ProcessEngine.Custom;

/// <summary>
/// The step "custom operation": runs a published operation made by a developer. The operation brings its own
/// settings (stored on the step as arg.name), a list of safe actions (set variables, read and write custom tables,
/// call custom functions, fail) and its outcomes. Nothing here runs code: expressions use the safe expression
/// language, and in a simulation or debug run the actions that would change data only describe what they would do.
/// </summary>
internal sealed class CustomOperationActivity(CustomRuntime runtime) : IProcessActivity
{
    private const int MaximumRowsChangedByOneAction = 1000;

    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.CustomOperation,
        "Custom operation",
        ActivityCategories.Custom,
        "Runs an operation a developer made in the Process Builder (Custom items). Pick the operation, then fill its settings.",
        "extension",
        [new ActivitySettingInfo("operationCode", "Operation", ActivitySettingKind.Text, true, "Code of a published custom operation.")],
        []);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        var operationCode = node.Setting("operationCode");
        if (operationCode is not null)
        {
            string? problem = null;
            try
            {
                Guard.Code(operationCode, "Operation code");
            }
            catch (DomainException exception)
            {
                problem = exception.Message;
            }
            if (problem is not null)
            {
                yield return problem;
            }
        }
    }

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var operation = await runtime.LoadPublishedAsync(CustomKind.Operation, context.RequiredSetting("operationCode"), cancellationToken);
        var body = CustomJson.Read<CustomOperationBody>(operation.PublishedJson!);
        var scope = new ExpressionScope(context.Now, context.Variables.Values);
        ReadSettings(context, body, scope);

        var done = new List<string>();
        var actionNumber = 0;
        foreach (var action in body.Actions)
        {
            actionNumber++;
            if (!string.IsNullOrWhiteSpace(action.Condition)
                && !ExpressionValues.AsCondition(ExpressionEvaluator.Evaluate(action.Condition, scope), action.Condition))
            {
                continue;
            }
            var failure = await RunActionAsync(context, scope, action, actionNumber, done, cancellationToken);
            if (failure is not null)
            {
                return ActivityResult.Fail(failure);
            }
        }

        var outcome = PickOutcome(body, scope);
        return ActivityResult.Next(outcome, $"{operation.Code}: {(done.Count == 0 ? "no action ran" : string.Join("; ", done))}");
    }

    /// <summary>Puts every setting of the operation into the scope as setting.name, converted by its kind.</summary>
    private static void ReadSettings(ActivityContext context, CustomOperationBody body, ExpressionScope scope)
    {
        foreach (var setting in body.Settings)
        {
            var text = context.Setting(CustomValidation.OperationArgumentPrefix + setting.Name) ?? setting.DefaultValue;
            if (string.IsNullOrWhiteSpace(text))
            {
                if (setting.IsRequired)
                {
                    throw new DomainException($"Setting '{setting.Label ?? setting.Name}' of the custom operation is required.");
                }
                scope.Set($"setting.{setting.Name}", null);
                continue;
            }
            object? value = setting.Kind.ToLowerInvariant() switch
            {
                "expression" => ExpressionEvaluator.Evaluate(text, scope),
                "template" => context.Render(text),
                "number" => ExpressionValues.TryNumber(text, out var number)
                    ? number
                    : throw new DomainException($"Setting '{setting.Label ?? setting.Name}' must be a number."),
                "boolean" => string.Equals(text, "true", StringComparison.OrdinalIgnoreCase),
                _ => text,
            };
            scope.Set($"setting.{setting.Name}", value);
        }
    }

    private static string? PickOutcome(CustomOperationBody body, ExpressionScope scope)
    {
        if (string.IsNullOrWhiteSpace(body.OutcomeExpression))
        {
            return body.Outcomes.FirstOrDefault();
        }
        var outcomeText = ExpressionValues.AsText(ExpressionEvaluator.Evaluate(body.OutcomeExpression, scope));
        var matching = body.Outcomes.FirstOrDefault(outcome => string.Equals(outcome, outcomeText, StringComparison.OrdinalIgnoreCase));
        return matching ?? throw new DomainException($"The outcome expression gave '{outcomeText}', which is not one of the outcomes ({string.Join(", ", body.Outcomes)}).");
    }

    /// <summary>Runs one action; returns a failure message when the step must fail.</summary>
    private async Task<string?> RunActionAsync(
        ActivityContext context,
        ExpressionScope scope,
        CustomAction action,
        int actionNumber,
        List<string> done,
        CancellationToken cancellationToken)
    {
        var label = $"action {actionNumber}";
        switch (action.Type)
        {
            case CustomActionType.SetVariables:
                foreach (var (name, expression) in CustomValidation.ParseAssignments(action.Assignments, label))
                {
                    Assign(context, scope, name, ExpressionEvaluator.Evaluate(expression, scope));
                }
                done.Add($"{label}: set variables");
                return null;
            case CustomActionType.TableInsert:
                await InsertAsync(context, scope, action, label, done, cancellationToken);
                return null;
            case CustomActionType.TableUpdate:
                await UpdateAsync(context, scope, action, label, done, cancellationToken);
                return null;
            case CustomActionType.TableFind:
                await FindAsync(context, scope, action, label, done, cancellationToken);
                return null;
            case CustomActionType.CallFunction:
                var arguments = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (var (parameterName, expression) in CustomValidation.ParseAssignments(action.Assignments, label))
                {
                    arguments[parameterName] = ExpressionEvaluator.Evaluate(expression, scope);
                }
                var result = await runtime.CallFunctionAsync(action.Target!, arguments, context.Now, cancellationToken);
                if (!string.IsNullOrWhiteSpace(action.ResultVariable))
                {
                    Assign(context, scope, action.ResultVariable, result);
                }
                done.Add($"{label}: {action.Target} = {ExpressionValues.AsText(result)}");
                return null;
            case CustomActionType.Fail:
                return RenderMessage(action.Message!, scope);
            default:
                return $"Action {actionNumber} has an unknown type.";
        }
    }

    private async Task InsertAsync(
        ActivityContext context,
        ExpressionScope scope,
        CustomAction action,
        string label,
        List<string> done,
        CancellationToken cancellationToken)
    {
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, action.Target!, cancellationToken);
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (columnName, expression) in CustomValidation.ParseAssignments(action.Assignments, label))
        {
            values[columnName] = ExpressionEvaluator.Evaluate(expression, scope);
        }
        if (context.IsSimulation)
        {
            // Check the values against the table, but do not add the row.
            CustomValidation.ConvertRow(runtime.TableBody(table), values, applyDefaults: true);
            done.Add($"{label}: would add a row to {table.Code}");
            return;
        }
        await runtime.InsertRowAsync(table, values, cancellationToken);
        done.Add($"{label}: added a row to {table.Code}");
    }

    private async Task UpdateAsync(
        ActivityContext context,
        ExpressionScope scope,
        CustomAction action,
        string label,
        List<string> done,
        CancellationToken cancellationToken)
    {
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, action.Target!, cancellationToken);
        var filter = EvaluateFilter(runtime.TableBody(table), action, scope, label);
        var rows = await runtime.FindRowsAsync(table, filter, cancellationToken);
        if (rows.Count > MaximumRowsChangedByOneAction)
        {
            throw new DomainException($"{label}: {rows.Count} rows match; one action changes at most {MaximumRowsChangedByOneAction}.");
        }
        var changes = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (columnName, expression) in CustomValidation.ParseAssignments(action.Assignments, label))
        {
            changes[columnName] = ExpressionEvaluator.Evaluate(expression, scope);
        }
        if (context.IsSimulation)
        {
            done.Add($"{label}: would change {rows.Count} row(s) of {table.Code}");
            return;
        }
        foreach (var row in rows)
        {
            await runtime.UpdateRowAsync(table, row, changes, cancellationToken);
        }
        done.Add($"{label}: changed {rows.Count} row(s) of {table.Code}");
    }

    private async Task FindAsync(
        ActivityContext context,
        ExpressionScope scope,
        CustomAction action,
        string label,
        List<string> done,
        CancellationToken cancellationToken)
    {
        var table = await runtime.LoadPublishedAsync(CustomKind.Table, action.Target!, cancellationToken);
        var filter = EvaluateFilter(runtime.TableBody(table), action, scope, label);
        var rows = await runtime.FindRowsAsync(table, filter, cancellationToken);
        var firstRowValues = rows.Count > 0 ? ProcessVariables.FromJson(rows[0].DataJson) : [];
        foreach (var (variableName, columnName) in CustomValidation.ParseAssignments(action.Assignments, label))
        {
            firstRowValues.TryGetValue(columnName, out var columnValue);
            Assign(context, scope, variableName, columnValue);
        }
        if (!string.IsNullOrWhiteSpace(action.ResultVariable))
        {
            Assign(context, scope, action.ResultVariable, (decimal)rows.Count);
        }
        done.Add($"{label}: found {rows.Count} row(s) in {table.Code}");
    }

    private static Dictionary<string, object?> EvaluateFilter(CustomTableBody table, CustomAction action, ExpressionScope scope, string label)
    {
        var filter = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (columnName, expression) in CustomValidation.ParseAssignments(action.Where, label))
        {
            var column = table.Columns.FirstOrDefault(candidate => string.Equals(candidate.Name, columnName, StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException($"{label}: the table has no column '{columnName}'.");
            filter[column.Name] = ProcessVariables.Coerce(column.Name, ExpressionEvaluator.Evaluate(expression, scope), column.Type);
        }
        return filter;
    }

    /// <summary>Writes a process variable and keeps the operation's own scope in step with it.</summary>
    private static void Assign(ActivityContext context, ExpressionScope scope, string variableName, object? value)
    {
        context.SetVariable(variableName, value);
        scope.Set(variableName, context.Variables[variableName]);
    }

    private static string RenderMessage(string template, ExpressionScope scope)
    {
        var rendered = new StringBuilder();
        var position = 0;
        while (position < template.Length)
        {
            var start = template.IndexOf("{{", position, StringComparison.Ordinal);
            var end = start < 0 ? -1 : template.IndexOf("}}", start + 2, StringComparison.Ordinal);
            if (start < 0 || end < 0)
            {
                rendered.Append(template, position, template.Length - position);
                break;
            }
            rendered.Append(template, position, start - position);
            rendered.Append(ExpressionValues.AsText(ExpressionEvaluator.Evaluate(template[(start + 2)..end], scope)));
            position = end + 2;
        }
        return rendered.ToString();
    }
}
