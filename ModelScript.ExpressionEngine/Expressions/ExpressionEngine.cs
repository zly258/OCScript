using ModelScript.Expressions.Localization;
using ModelScript.Expressions.Evaluation;
using ModelScript.Expressions.Parsing;
using ModelScript.Expressions.Tokenizing;
using System.Collections.Generic;

namespace ModelScript.Expressions
{
    /// <summary>
    /// Custom expression engine supporting arithmetic, variables, parentheses, and common math functions.
    /// </summary>
    public static class ExpressionEngine
    {
        public static ExpressionEvaluationResult Evaluate(string expression)
        {
            return Evaluate(expression, new ExpressionEvaluationContext());
        }

        public static ExpressionEvaluationResult Evaluate(string expression, IDictionary<string, object> variables)
        {
            return Evaluate(expression, ExpressionEvaluationContext.FromObjects(variables));
        }

        public static ExpressionEvaluationResult Evaluate(string expression, ExpressionEvaluationContext context)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return ExpressionEvaluationResult.FromError(ExpressionText.EmptyExpression, 0);
            }

            ExpressionTokenizer tokenizer = new ExpressionTokenizer(expression);
            List<ExpressionToken> tokens = tokenizer.Tokenize();
            if (tokenizer.Diagnostics.Count > 0)
            {
                ExpressionEvaluationResult result = new ExpressionEvaluationResult { Success = false, NormalizedExpression = expression };
                result.Diagnostics.AddRange(tokenizer.Diagnostics);
                return result;
            }

            ExpressionParser parser = new ExpressionParser(tokens);
            ExpressionNode node = parser.Parse();
            if (parser.Diagnostics.Count > 0)
            {
                ExpressionEvaluationResult result = new ExpressionEvaluationResult { Success = false, NormalizedExpression = expression };
                result.Diagnostics.AddRange(parser.Diagnostics);
                return result;
            }

            return new ExpressionEvaluator().Evaluate(node, context, expression);
        }

        public static HashSet<string> GetVariables(string expression)
        {
            HashSet<string> variables = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(expression))
            {
                return variables;
            }

            ExpressionTokenizer tokenizer = new ExpressionTokenizer(expression);
            List<ExpressionToken> tokens = tokenizer.Tokenize();
            if (tokenizer.Diagnostics.Count > 0)
            {
                return variables;
            }

            ExpressionParser parser = new ExpressionParser(tokens);
            ExpressionNode node = parser.Parse();
            if (parser.Diagnostics.Count > 0 || node == null)
            {
                return variables;
            }

            node.CollectVariables(variables);
            return variables;
        }
    }
}

