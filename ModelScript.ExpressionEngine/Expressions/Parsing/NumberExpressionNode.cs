using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Numeric constant node.
    /// </summary>
    public sealed class NumberExpressionNode : ExpressionNode
    {
        private readonly double _value;

        public NumberExpressionNode(double value)
        {
            _value = value;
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
