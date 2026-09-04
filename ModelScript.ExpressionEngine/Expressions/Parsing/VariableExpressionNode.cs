using ModelScript.Expressions.Localization;
using ModelScript.Expressions.Evaluation;
using System;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Variable reference node.
    /// </summary>
    public sealed class VariableExpressionNode : ExpressionNode
    {
        private readonly string _name;

        public VariableExpressionNode(string name)
        {
            _name = name;
        }

        public string Name
        {
            get { return _name; }
        }

        public override object Evaluate(ExpressionEvaluationContext context)
        {
            if (string.Equals(_name, "true", StringComparison.OrdinalIgnoreCase))
            {
                return 1.0;
            }

            if (string.Equals(_name, "false", StringComparison.OrdinalIgnoreCase))
            {
                return 0.0;
            }

            if (!context.TryGetVariableObject(_name, out object value))
            {
                throw new InvalidOperationException(ExpressionText.UnknownVariable(_name));
            }

            return value;
        }

        public override void CollectVariables(ISet<string> variables)
        {
            if (!string.Equals(_name, "pi", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(_name, "e", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(_name, "true", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(_name, "false", StringComparison.OrdinalIgnoreCase))
            {
                variables.Add(_name);
            }
        }
    }
}
