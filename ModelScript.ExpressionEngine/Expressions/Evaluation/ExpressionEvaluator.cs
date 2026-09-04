using ModelScript.Expressions.Parsing;
using ModelScript.Expressions.Localization;
using System;

namespace ModelScript.Expressions.Evaluation
{
    /// <summary>
    /// Evaluates an expression syntax tree.
    /// </summary>
    public static class ExpressionEvaluator
    {
        public static ExpressionEvaluationResult Evaluate(ExpressionNode node, ExpressionEvaluationContext context, string expression)
        {
            try
            {
                object value = node.Evaluate(context ?? new ExpressionEvaluationContext());
                if ((value is double doubleValue && !double.IsFinite(doubleValue))
                    || (value is float floatValue && !float.IsFinite(floatValue)))
                {
                    return ExpressionEvaluationResult.FromError(ExpressionText.NumericResultMustBeFinite, -1);
                }

                return ExpressionEvaluationResult.FromValue(value, expression);
            }
            catch (Exception ex)
            {
                return ExpressionEvaluationResult.FromError(ex.Message, -1);
            }
        }
    }
}
