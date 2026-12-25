using System.Text;
using System.Text.RegularExpressions;

namespace MES.Configuration;

/// <summary>
/// Replaces ${Name} in a value with the variable of that name (for example ${AppAddress}). Variables may use other
/// variables. A variable that does not exist, or a loop of variables, is reported as an error.
/// </summary>
public static partial class VariableResolver
{
    [GeneratedRegex(@"\$\{([A-Za-z_][A-Za-z0-9_]*)\}")]
    private static partial Regex VariablePattern();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex NamePattern();

    public static bool IsValidName(string name)
    {
        return NamePattern().IsMatch(name);
    }

    public static IReadOnlyList<string> FindVariableNames(string value)
    {
        return VariablePattern().Matches(value).Select(match => match.Groups[1].Value).Distinct().ToList();
    }

    /// <summary>Resolves a value; throws <see cref="VariableResolutionException"/> when a variable is unknown or loops.</summary>
    public static string Resolve(string value, IReadOnlyDictionary<string, string> variables)
    {
        return ResolveInternal(value, variables, []);
    }

    /// <summary>Like <see cref="Resolve"/> but returns the error text instead of throwing.</summary>
    public static bool TryResolve(string value, IReadOnlyDictionary<string, string> variables, out string resolved, out string error)
    {
        try
        {
            resolved = Resolve(value, variables);
            error = "";
            return true;
        }
        catch (VariableResolutionException exception)
        {
            resolved = value;
            error = exception.Message;
            return false;
        }
    }

    private static string ResolveInternal(string value, IReadOnlyDictionary<string, string> variables, Stack<string> path)
    {
        if (!value.Contains("${", StringComparison.Ordinal))
        {
            return value;
        }

        var result = new StringBuilder();
        var position = 0;
        foreach (Match match in VariablePattern().Matches(value))
        {
            result.Append(value, position, match.Index - position);
            var name = match.Groups[1].Value;
            if (path.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new VariableResolutionException(
                    $"The variables refer to each other in a loop: {string.Join(" -> ", path.Reverse())} -> {name}.");
            }
            var foundName = variables.Keys.FirstOrDefault(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase));
            if (foundName is null)
            {
                throw new VariableResolutionException($"The variable ${{{name}}} is not defined on the System settings tab.");
            }
            path.Push(name);
            result.Append(ResolveInternal(variables[foundName], variables, path));
            path.Pop();
            position = match.Index + match.Length;
        }
        result.Append(value, position, value.Length - position);
        return result.ToString();
    }
}

public sealed class VariableResolutionException(string message) : Exception(message);
