using System.Text;

namespace MES.MachineIntegration.Integrator;

/// <summary>
/// Text with point macros, for example <c>{Line1\Counters\Good} parts at {Line1\Counters\Good.TimeStamp}</c>. Used for
/// log lines, Andon messages and process inputs. A macro is a point reference with the same optional property as in
/// a formula. Write <c>{{</c> for a brace that is meant literally.
/// </summary>
public sealed class FormulaTemplate
{
    private readonly List<(string? Literal, PointNode? Point)> _parts = [];
    private readonly List<string> _pointAliases = [];

    private FormulaTemplate(string text)
    {
        Text = text;
    }

    public string Text { get; }

    public IReadOnlyList<string> PointAliases => _pointAliases;

    public static FormulaTemplate Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var template = new FormulaTemplate(text);
        var literal = new StringBuilder();
        var position = 0;
        while (position < text.Length)
        {
            var current = text[position];
            if (current == '{' && position + 1 < text.Length && text[position + 1] == '{')
            {
                literal.Append('{');
                position += 2;
                continue;
            }
            if (current != '{')
            {
                literal.Append(current);
                position++;
                continue;
            }
            var closing = text.IndexOf('}', position);
            if (closing < 0)
            {
                throw new FormulaException($"A macro is missing its closing brace (at position {position + 1}).");
            }
            if (literal.Length > 0)
            {
                template._parts.Add((literal.ToString(), null));
                literal.Clear();
            }
            var macro = text[position..(closing + 1)];
            // A macro is exactly a point reference, so it is parsed with the formula parser.
            var formula = Formula.Parse(macro);
            var pointNode = formula.AsSinglePoint()
                ?? throw new FormulaException($"'{macro}' is not a point macro.");
            template._parts.Add((null, pointNode));
            foreach (var alias in formula.PointAliases)
            {
                if (!template._pointAliases.Contains(alias, StringComparer.OrdinalIgnoreCase))
                {
                    template._pointAliases.Add(alias);
                }
            }
            position = closing + 1;
        }
        if (literal.Length > 0)
        {
            template._parts.Add((literal.ToString(), null));
        }
        return template;
    }

    public string Expand(IPointReadings readings)
    {
        var result = new StringBuilder();
        foreach (var (literal, point) in _parts)
        {
            if (literal is not null)
            {
                result.Append(literal);
            }
            else
            {
                result.Append(FormulaValue.ToText(point!.Evaluate(readings)));
            }
        }
        return result.ToString();
    }
}
