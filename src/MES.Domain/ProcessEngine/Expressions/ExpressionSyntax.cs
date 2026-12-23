namespace MES.Domain.ProcessEngine.Expressions;

/// <summary>Kinds of token in a rule or process expression.</summary>
internal enum TokenKind
{
    Number,
    Text,
    Identifier,
    True,
    False,
    Null,
    And,
    Or,
    Not,
    Equal,
    NotEqual,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,
    Plus,
    Minus,
    Multiply,
    Divide,
    Modulo,
    OpenParenthesis,
    CloseParenthesis,
    Comma,
    End,
}

internal sealed record ExpressionToken(TokenKind Kind, string Text, int Position);

/// <summary>A node of a parsed expression.</summary>
public abstract record ExpressionNode;

public sealed record LiteralNode(object? Value) : ExpressionNode;

/// <summary>A variable or fact such as <c>machine.status</c> or <c>quantity</c>.</summary>
public sealed record VariableNode(string Name) : ExpressionNode;

public sealed record UnaryNode(string Operator, ExpressionNode Operand) : ExpressionNode;

public sealed record BinaryNode(string Operator, ExpressionNode Left, ExpressionNode Right) : ExpressionNode;

public sealed record FunctionCallNode(string FunctionName, IReadOnlyList<ExpressionNode> Arguments) : ExpressionNode;
