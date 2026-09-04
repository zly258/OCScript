using ModelScript.Expressions.Localization;
namespace ModelScript.Expressions.Evaluation
{
    /// <summary>
    /// Represents diagnostic information produced during expression parsing or evaluation.
    /// </summary>
    public sealed class ExpressionDiagnostic
    {
        public ExpressionDiagnostic(string message, int position)
        {
            Message = message;
            Position = position;
        }

        public string Message { get; private set; }

        public int Position { get; private set; }

        public override string ToString()
        {
            if (Position >= 0)
            {
                return ExpressionText.AtPosition(Position, Message);
            }

            return Message;
        }
    }
}

