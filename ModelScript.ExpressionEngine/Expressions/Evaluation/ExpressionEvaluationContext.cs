using System;
using System.Collections.Generic;

namespace ModelScript.Expressions.Evaluation
{
    /// <summary>
    /// Expression evaluation context providing variable value resolution.
    /// </summary>
    public sealed class ExpressionEvaluationContext
    {
        private readonly Dictionary<string, object> _variables;

        public ExpressionEvaluationContext()
            : this(null)
        {
        }

        public ExpressionEvaluationContext(IDictionary<string, object> variables)
        {
            _variables = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            if (variables == null)
            {
                return;
            }

            foreach (KeyValuePair<string, object> pair in variables)
            {
                if (!string.IsNullOrWhiteSpace(pair.Key))
                {
                    _variables[pair.Key] = pair.Value;
                }
            }
        }

        public bool TryGetVariable(string name, out double value)
        {
            if (TryGetVariableObject(name, out object rawValue))
            {
                return ExpressionValueUtility.TryConvertToDouble(rawValue, out value);
            }

            value = 0d;
            return false;
        }

        public bool TryGetVariableObject(string name, out object value)
        {
            if (string.Equals(name, "pi", StringComparison.OrdinalIgnoreCase))
            {
                value = Math.PI;
                return true;
            }

            if (string.Equals(name, "e", StringComparison.OrdinalIgnoreCase))
            {
                value = Math.E;
                return true;
            }

            return _variables.TryGetValue(name, out value);
        }

        public static ExpressionEvaluationContext FromObjects(IDictionary<string, object> variables)
        {
            return new ExpressionEvaluationContext(variables);
        }
    }
}
