using System.Globalization;
using System.Text;
using MES.Domain.Common;

namespace MES.Domain.ProcessEngine.Expressions;

/// <summary>
/// Parses the expression language used by business rules, decision branches and process variables. It is a small,
/// safe language: it can read variables and call a fixed list of functions, but it cannot run code, reach the
/// database or change anything. Examples:
/// <code>
/// machine.status = "NOK"
/// lot.isExpired and startsWith(material.code, "RM-")
/// torque.value &lt; 18.5 or torque.value &gt; 21.5
/// between(temperature, 60, 75) and not isEmpty(batch.number)
/// </code>
/// Comparison uses <c>=</c> or <c>==</c>, <c>!=</c> or <c>&lt;&gt;</c>, <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>,
/// <c>&gt;=</c>; logic uses <c>and</c> / <c>&amp;&amp;</c>, <c>or</c> / <c>||</c>, <c>not</c> / <c>!</c>; arithmetic uses
/// <c>+ - * / %</c> (<c>+</c> also joins text). Text is written in single or double quotes. Keywords are not case-sensitive.
/// </summary>
public static class ExpressionParser
{
    public const int MaximumLength = 4000;

    public static ExpressionNode Parse(string? expressionText)
    {
        if (string.IsNullOrWhiteSpace(expressionText))
        {
            throw new DomainException("The expression is empty.");
        }
        if (expressionText.Length > MaximumLength)
        {
            throw new DomainException($"The expression is longer than {MaximumLength} characters.");
        }
        var tokens = Tokenize(expressionText);
        var parser = new Parser(tokens);
        var expression = parser.ParseExpression();
        parser.ExpectEnd();
        return expression;
    }

    /// <summary>Checks the syntax; returns the error message, or null when the expression is valid.</summary>
    public static string? SyntaxError(string? expressionText)
    {
        try
        {
            Parse(expressionText);
            return null;
        }
        catch (DomainException exception)
        {
            return exception.Message;
        }
    }

    /// <summary>All variable names the expression reads, for checking them against the known variables and facts.</summary>
    public static IReadOnlyList<string> VariablesOf(ExpressionNode expression)
    {
        var variableNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        CollectVariables(expression, variableNames);
        return variableNames.ToList();
    }

    private static void CollectVariables(ExpressionNode expression, ISet<string> variableNames)
    {
        switch (expression)
        {
            case VariableNode variable:
                variableNames.Add(variable.Name);
                break;
            case UnaryNode unary:
                CollectVariables(unary.Operand, variableNames);
                break;
            case BinaryNode binary:
                CollectVariables(binary.Left, variableNames);
                CollectVariables(binary.Right, variableNames);
                break;
            case FunctionCallNode functionCall:
                foreach (var argument in functionCall.Arguments)
                {
                    CollectVariables(argument, variableNames);
                }
                break;
        }
    }

    // ---- lexer ----------------------------------------------------------------------------------

    private static List<ExpressionToken> Tokenize(string text)
    {
        var tokens = new List<ExpressionToken>();
        var position = 0;
        while (position < text.Length)
        {
            var character = text[position];
            if (char.IsWhiteSpace(character))
            {
                position++;
                continue;
            }
            var start = position;
            if (char.IsAsciiDigit(character))
            {
                position = ReadNumber(text, position);
                tokens.Add(new ExpressionToken(TokenKind.Number, text[start..position], start));
                continue;
            }
            if (char.IsAsciiLetter(character) || character == '_')
            {
                while (position < text.Length && IsIdentifierCharacter(text[position]))
                {
                    position++;
                }
                var word = text[start..position];
                if (word.EndsWith('.'))
                {
                    throw new DomainException($"Name '{word}' at position {start + 1} cannot end with a dot.");
                }
                tokens.Add(new ExpressionToken(KeywordKind(word), word, start));
                continue;
            }
            if (character is '"' or '\'')
            {
                var (value, nextPosition) = ReadText(text, position);
                tokens.Add(new ExpressionToken(TokenKind.Text, value, start));
                position = nextPosition;
                continue;
            }
            var twoCharacters = position + 1 < text.Length ? text.Substring(position, 2) : string.Empty;
            var twoCharacterKind = twoCharacters switch
            {
                "==" => TokenKind.Equal,
                "!=" => TokenKind.NotEqual,
                "<>" => TokenKind.NotEqual,
                "<=" => TokenKind.LessOrEqual,
                ">=" => TokenKind.GreaterOrEqual,
                "&&" => TokenKind.And,
                "||" => TokenKind.Or,
                _ => (TokenKind?)null,
            };
            if (twoCharacterKind is { } kindOfTwo)
            {
                tokens.Add(new ExpressionToken(kindOfTwo, twoCharacters, start));
                position += 2;
                continue;
            }
            var oneCharacterKind = character switch
            {
                '=' => TokenKind.Equal,
                '<' => TokenKind.Less,
                '>' => TokenKind.Greater,
                '!' => TokenKind.Not,
                '+' => TokenKind.Plus,
                '-' => TokenKind.Minus,
                '*' => TokenKind.Multiply,
                '/' => TokenKind.Divide,
                '%' => TokenKind.Modulo,
                '(' => TokenKind.OpenParenthesis,
                ')' => TokenKind.CloseParenthesis,
                ',' => TokenKind.Comma,
                _ => throw new DomainException($"Unexpected character '{character}' at position {position + 1}."),
            };
            tokens.Add(new ExpressionToken(oneCharacterKind, character.ToString(), start));
            position++;
        }
        tokens.Add(new ExpressionToken(TokenKind.End, string.Empty, text.Length));
        return tokens;
    }

    private static bool IsIdentifierCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == '_' || character == '.';
    }

    private static TokenKind KeywordKind(string word)
    {
        return word.ToLowerInvariant() switch
        {
            "and" => TokenKind.And,
            "or" => TokenKind.Or,
            "not" => TokenKind.Not,
            "true" => TokenKind.True,
            "false" => TokenKind.False,
            "null" => TokenKind.Null,
            _ => TokenKind.Identifier,
        };
    }

    private static int ReadNumber(string text, int position)
    {
        var seenDecimalPoint = false;
        while (position < text.Length)
        {
            var character = text[position];
            if (char.IsAsciiDigit(character))
            {
                position++;
            }
            else if (character == '.' && !seenDecimalPoint && position + 1 < text.Length && char.IsAsciiDigit(text[position + 1]))
            {
                seenDecimalPoint = true;
                position++;
            }
            else
            {
                break;
            }
        }
        return position;
    }

    private static (string Value, int NextPosition) ReadText(string text, int position)
    {
        var quote = text[position];
        var builder = new StringBuilder();
        position++;
        while (position < text.Length)
        {
            var character = text[position];
            if (character == '\\' && position + 1 < text.Length)
            {
                var escaped = text[position + 1];
                builder.Append(escaped switch
                {
                    'n' => '\n',
                    't' => '\t',
                    _ => escaped,
                });
                position += 2;
                continue;
            }
            if (character == quote)
            {
                return (builder.ToString(), position + 1);
            }
            builder.Append(character);
            position++;
        }
        throw new DomainException("A text value is missing its closing quote.");
    }

    // ---- recursive-descent parser ---------------------------------------------------------------

    private sealed class Parser(List<ExpressionToken> tokens)
    {
        private const int MaximumDepth = 64;
        private int tokenIndex;
        private int depth;

        private ExpressionToken Current => tokens[tokenIndex];

        public void ExpectEnd()
        {
            if (Current.Kind != TokenKind.End)
            {
                throw new DomainException($"Unexpected '{Current.Text}' at position {Current.Position + 1}.");
            }
        }

        public ExpressionNode ParseExpression()
        {
            depth++;
            if (depth > MaximumDepth)
            {
                throw new DomainException("The expression is nested too deeply.");
            }
            var expression = ParseOr();
            depth--;
            return expression;
        }

        private ExpressionNode ParseOr()
        {
            var left = ParseAnd();
            while (Current.Kind == TokenKind.Or)
            {
                tokenIndex++;
                var right = ParseAnd();
                left = new BinaryNode("or", left, right);
            }
            return left;
        }

        private ExpressionNode ParseAnd()
        {
            var left = ParseNot();
            while (Current.Kind == TokenKind.And)
            {
                tokenIndex++;
                var right = ParseNot();
                left = new BinaryNode("and", left, right);
            }
            return left;
        }

        private ExpressionNode ParseNot()
        {
            if (Current.Kind == TokenKind.Not)
            {
                tokenIndex++;
                var operand = ParseNot();
                return new UnaryNode("not", operand);
            }
            return ParseComparison();
        }

        private ExpressionNode ParseComparison()
        {
            var left = ParseAdditive();
            var operatorText = Current.Kind switch
            {
                TokenKind.Equal => "=",
                TokenKind.NotEqual => "!=",
                TokenKind.Less => "<",
                TokenKind.LessOrEqual => "<=",
                TokenKind.Greater => ">",
                TokenKind.GreaterOrEqual => ">=",
                _ => null,
            };
            if (operatorText is null)
            {
                return left;
            }
            tokenIndex++;
            var right = ParseAdditive();
            return new BinaryNode(operatorText, left, right);
        }

        private ExpressionNode ParseAdditive()
        {
            var left = ParseMultiplicative();
            while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
            {
                var operatorText = Current.Kind == TokenKind.Plus ? "+" : "-";
                tokenIndex++;
                var right = ParseMultiplicative();
                left = new BinaryNode(operatorText, left, right);
            }
            return left;
        }

        private ExpressionNode ParseMultiplicative()
        {
            var left = ParseUnary();
            while (Current.Kind is TokenKind.Multiply or TokenKind.Divide or TokenKind.Modulo)
            {
                var operatorText = Current.Kind switch
                {
                    TokenKind.Multiply => "*",
                    TokenKind.Divide => "/",
                    _ => "%",
                };
                tokenIndex++;
                var right = ParseUnary();
                left = new BinaryNode(operatorText, left, right);
            }
            return left;
        }

        private ExpressionNode ParseUnary()
        {
            if (Current.Kind == TokenKind.Minus)
            {
                tokenIndex++;
                var operand = ParseUnary();
                return new UnaryNode("-", operand);
            }
            if (Current.Kind == TokenKind.Not)
            {
                tokenIndex++;
                var operand = ParseUnary();
                return new UnaryNode("not", operand);
            }
            return ParsePrimary();
        }

        private ExpressionNode ParsePrimary()
        {
            var token = Current;
            switch (token.Kind)
            {
                case TokenKind.Number:
                    tokenIndex++;
                    return new LiteralNode(decimal.Parse(token.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture));
                case TokenKind.Text:
                    tokenIndex++;
                    return new LiteralNode(token.Text);
                case TokenKind.True:
                    tokenIndex++;
                    return new LiteralNode(true);
                case TokenKind.False:
                    tokenIndex++;
                    return new LiteralNode(false);
                case TokenKind.Null:
                    tokenIndex++;
                    return new LiteralNode(null);
                case TokenKind.OpenParenthesis:
                {
                    tokenIndex++;
                    var inner = ParseExpression();
                    Expect(TokenKind.CloseParenthesis, ")");
                    return inner;
                }
                case TokenKind.Identifier:
                {
                    tokenIndex++;
                    if (Current.Kind == TokenKind.OpenParenthesis)
                    {
                        return ParseFunctionCall(token);
                    }
                    return new VariableNode(token.Text);
                }
                case TokenKind.End:
                    throw new DomainException("The expression ends too early.");
                default:
                    throw new DomainException($"Unexpected '{token.Text}' at position {token.Position + 1}.");
            }
        }

        private ExpressionNode ParseFunctionCall(ExpressionToken nameToken)
        {
            var functionName = nameToken.Text.ToLowerInvariant();
            if (!ExpressionFunctions.IsKnown(functionName))
            {
                throw new DomainException($"Unknown function '{nameToken.Text}' at position {nameToken.Position + 1}.");
            }
            tokenIndex++;
            var arguments = new List<ExpressionNode>();
            if (Current.Kind != TokenKind.CloseParenthesis)
            {
                arguments.Add(ParseExpression());
                while (Current.Kind == TokenKind.Comma)
                {
                    tokenIndex++;
                    arguments.Add(ParseExpression());
                }
            }
            Expect(TokenKind.CloseParenthesis, ")");
            ExpressionFunctions.CheckArgumentCount(functionName, arguments.Count);
            return new FunctionCallNode(functionName, arguments);
        }

        private void Expect(TokenKind kind, string text)
        {
            if (Current.Kind != kind)
            {
                throw new DomainException($"Expected '{text}' at position {Current.Position + 1}.");
            }
            tokenIndex++;
        }
    }
}
