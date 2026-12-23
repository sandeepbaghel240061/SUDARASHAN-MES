using System.Text.Json;
using MES.Domain.Common;
using MES.Domain.Machines;

namespace MES.MachineIntegration.Integrator;

/// <summary>Settings of a Log to file action.</summary>
public sealed record LogToFileParameters(string FileName, string Format);

/// <summary>Settings of an Invoke process action. Inputs map process variable names to text templates.</summary>
public sealed record InvokeProcessParameters(
    string ProcessCode,
    string? BusinessKeyTemplate,
    Dictionary<string, string>? Inputs);

/// <summary>One value to write: the point alias and the formula that calculates the value.</summary>
public sealed record WriteAssignment(string PointAlias, string ValueFormula);

/// <summary>Settings of a Write points action.</summary>
public sealed record WriteTagsParameters(List<WriteAssignment> Assignments, string? Reason);

/// <summary>Settings of a Raise Andon action.</summary>
public sealed record RaiseAndonParameters(Guid MachineId, AndonCategory Category, string MessageTemplate);

/// <summary>Reads and checks the JSON parameters of an action.</summary>
public static class ActionParameters
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    public static string Serialize<T>(T parameters)
    {
        return JsonSerializer.Serialize(parameters, JsonOptions);
    }

    public static T Read<T>(string json)
    {
        try
        {
            var parameters = JsonSerializer.Deserialize<T>(json, JsonOptions);
            if (parameters is null)
            {
                throw new DomainException("The action parameters are empty.");
            }
            return parameters;
        }
        catch (JsonException exception)
        {
            throw new DomainException($"The action parameters are not valid: {exception.Message}");
        }
    }

    /// <summary>
    /// Checks the parameters of an action of the given type and returns the normalized JSON and the aliases of all
    /// points whose values the action reads (so the caller can check that they belong to the group). The target
    /// points of a Write points action are not included: they are checked for being writable instead.
    /// </summary>
    public static (string NormalizedJson, IReadOnlyList<string> PointAliases) Validate(
        ActionType type,
        string json)
    {
        var pointAliases = new List<string>();
        switch (type)
        {
            case ActionType.LogToFile:
                var logParameters = Read<LogToFileParameters>(json);
                ValidateLogFileName(logParameters.FileName);
                var logFormat = Guard.Required(logParameters.Format, "Log format", 1000);
                AddTemplateAliases(logFormat, pointAliases);
                return (Serialize(logParameters with { Format = logFormat }), pointAliases);

            case ActionType.InvokeProcess:
                var processParameters = Read<InvokeProcessParameters>(json);
                var processCode = Guard.Required(processParameters.ProcessCode, "Process code", 50);
                if (processParameters.BusinessKeyTemplate is { Length: > 0 } businessKeyTemplate)
                {
                    AddTemplateAliases(businessKeyTemplate, pointAliases);
                }
                foreach (var (inputName, inputTemplate) in processParameters.Inputs ?? [])
                {
                    Guard.Required(inputName, "Process input name", 100);
                    AddTemplateAliases(inputTemplate ?? string.Empty, pointAliases);
                }
                return (Serialize(processParameters with { ProcessCode = processCode }), pointAliases);

            case ActionType.WriteTags:
                var writeParameters = Read<WriteTagsParameters>(json);
                if (writeParameters.Assignments is null || writeParameters.Assignments.Count == 0)
                {
                    throw new DomainException("A Write points action needs at least one assignment.");
                }
                foreach (var assignment in writeParameters.Assignments)
                {
                    Guard.Required(assignment.PointAlias, "Point alias", 300);
                    var formula = ParseFormula(assignment.ValueFormula, $"value of {assignment.PointAlias}");
                    pointAliases.AddRange(formula.PointAliases);
                }
                return (Serialize(writeParameters), pointAliases);

            case ActionType.RaiseAndon:
                var andonParameters = Read<RaiseAndonParameters>(json);
                if (andonParameters.MachineId == Guid.Empty)
                {
                    throw new DomainException("A Raise Andon action needs a machine.");
                }
                var message = Guard.Required(andonParameters.MessageTemplate, "Andon message", 500);
                AddTemplateAliases(message, pointAliases);
                return (Serialize(andonParameters with { MessageTemplate = message }), pointAliases);

            default:
                throw new DomainException($"Action type {type} is not supported.");
        }
    }

    /// <summary>A log file name is a plain name. The directory is fixed by the server configuration.</summary>
    public static void ValidateLogFileName(string? fileName)
    {
        var name = Guard.Required(fileName, "File name", 100);
        var hasPathCharacters = name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0;
        if (hasPathCharacters || name.StartsWith('.') || name.Contains(".."))
        {
            throw new DomainException(
                "The file name must be a plain name such as 'line1-counts.log'. The folder is set by the server.");
        }
    }

    public static Formula ParseFormula(string? text, string what)
    {
        try
        {
            return Formula.Parse(text ?? string.Empty);
        }
        catch (FormulaException exception)
        {
            throw new DomainException($"Formula for {what}: {exception.Message}");
        }
    }

    private static void AddTemplateAliases(string templateText, List<string> pointAliases)
    {
        try
        {
            var template = FormulaTemplate.Parse(templateText);
            pointAliases.AddRange(template.PointAliases);
        }
        catch (FormulaException exception)
        {
            throw new DomainException($"Text '{templateText}': {exception.Message}");
        }
    }
}
