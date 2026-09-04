namespace ModelScript.Expressions.Tokenizing
{
    /// <summary>
    /// Represents a single expression lexical token.
    /// </summary>
    public sealed class ExpressionToken
    {
        public ExpressionToken(ExpressionTokenType type, string text, int position)
        {
            Type = type;
            Text = text;
            Position = position;
        }

        public ExpressionTokenType Type { get; private set; }

        public string Text { get; private set; }

        public int Position { get; private set; }

        public override string ToString()
        {
            return Type + ":" + Text;
        }
    }
}

