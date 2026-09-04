using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Expressions.Evaluation
{
    /// <summary>
    /// Represents the result of an expression evaluation.
    /// </summary>
    public sealed class ExpressionEvaluationResult
    {
        public bool Success { get; set; }

        public object RawValue { get; set; }

        public string NormalizedExpression { get; set; }

        public List<ExpressionDiagnostic> Diagnostics { get; private set; }

        public string ErrorMessage
        {
            get
            {
                if (Diagnostics == null || Diagnostics.Count == 0)
                {
                    return string.Empty;
                }

                return string.Join("; ", Diagnostics.Select(x => x.ToString()).ToArray());
            }
        }

        public ExpressionEvaluationResult()
        {
            Diagnostics = new List<ExpressionDiagnostic>();
        }

        public bool TryGetDouble(out double value)
        {
            if (!Success)
            {
                value = default;
                return false;
            }

            return ExpressionValueUtility.TryConvertToDouble(RawValue, out value);
        }

        public static ExpressionEvaluationResult FromValue(object value, string expression)
        {
            return new ExpressionEvaluationResult
            {
                Success = true,
                RawValue = value,
                NormalizedExpression = expression
            };
        }

        public static ExpressionEvaluationResult FromError(string message, int position)
        {
            ExpressionEvaluationResult result = new ExpressionEvaluationResult
            {
                Success = false
            };
            result.Diagnostics.Add(new ExpressionDiagnostic(message, position));
            return result;
        }
    }
}
