using ModelScript.Expressions.Localization;
using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Unary operation node for handling signs and logical negation.
    /// </summary>
    public sealed class UnaryExpressionNode : ExpressionNode
    {
        private readonly string _operator;
        private readonly ExpressionNode _operand;

        public UnaryExpressionNode(string operatorText, ExpressionNode operand)
        {
            _operator = operatorText;
            _operand = operand;
        }

        public override object Evaluate(ExpressionEvaluationContext context)
        {
            object value = _operand.Evaluate(context);
            switch (_operator)
            {
                case "-": return -ExpressionValueUtility.ConvertToDouble(value, ExpressionText.UnaryMinusNumeric);
                case "+": return ExpressionValueUtility.ConvertToDouble(value, ExpressionText.UnaryPlusNumeric);
                case "!": return ExpressionValueUtility.IsTrue(value) ? 0.0 : 1.0;
                default: return value;
            }
        }

        public override void CollectVariables(ISet<string> variables)
        {
            _operand.CollectVariables(variables);
        }
    }
}
