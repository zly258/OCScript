namespace ModelScript.Expressions.Tokenizing
{
    /// <summary>
    /// Expression lexical token types.
    /// </summary>
    public enum ExpressionTokenType
    {
        Number,
        String,
        Identifier,
        Plus,
        Minus,
        Multiply,
        Divide,
        Modulo,
        Power,
        LeftParenthesis,
        RightParenthesis,
        Comma,
        Question,
        Colon,
        GreaterThan,
        GreaterThanOrEqual,
        LessThan,
        LessThanOrEqual,
        Equal,
        NotEqual,
        LogicalAnd,
        LogicalOr,
        LogicalNot,
        End
    }
}
