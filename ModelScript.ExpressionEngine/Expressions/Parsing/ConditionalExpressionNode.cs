using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Ternary conditional expression node, in the form condition ? trueValue : falseValue.
    /// </summary>
    public sealed class ConditionalExpressionNode : ExpressionNode
    {
        private readonly ExpressionNode _condition;
        private readonly ExpressionNode _trueExpression;
        private readonly ExpressionNode _falseExpression;

        public ConditionalExpressionNode(ExpressionNode condition, ExpressionNode trueExpression, ExpressionNode falseExpression)
        {
            _condition = condition;
            _trueExpression = trueExpression;
            _falseExpression = falseExpression;
        }

        public override object Evaluate(ExpressionEvaluationContext context)
        {
            return ExpressionValueUtility.IsTrue(_condition.Evaluate(context))
                ? _trueExpression.Evaluate(context)
                : _falseExpression.Evaluate(context);
        }

        public override void CollectVariables(ISet<string> variables)
        {
            _condition.CollectVariables(variables);
            _trueExpression.CollectVariables(variables);
            _falseExpression.CollectVariables(variables);
        }
    }
}
