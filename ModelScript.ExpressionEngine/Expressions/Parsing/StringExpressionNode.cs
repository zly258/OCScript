using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    public sealed class StringExpressionNode : ExpressionNode
    {
        private readonly string _value;

        public StringExpressionNode(string value)
        {
            _value = value ?? string.Empty;
        }

        public override object Evaluate(ExpressionEvaluationContext context)
        {
            return _value;
        }

        public override void CollectVariables(ISet<string> variables)
        {
        }
    }
}
