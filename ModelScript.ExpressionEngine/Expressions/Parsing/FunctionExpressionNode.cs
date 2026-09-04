using ModelScript.Expressions.Evaluation;
using ModelScript.Expressions.Functions;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Function call node.
    /// </summary>
    public sealed class FunctionExpressionNode : ExpressionNode
    {
        private readonly string _name;
        private readonly List<ExpressionNode> _arguments;

        public FunctionExpressionNode(string name, List<ExpressionNode> arguments)
        {
            _name = name;
            _arguments = arguments ?? new List<ExpressionNode>();
        }

        public string Name
        {
            get { return _name; }
        }

        public override object Evaluate(ExpressionEvaluationContext context)
        {
            List<object> values = new List<object>();
            foreach (ExpressionNode argument in _arguments)
            {
                values.Add(argument.Evaluate(context));
            }

            return ExpressionFunctionRegistry.Evaluate(_name, values);
        }

        public override void CollectVariables(ISet<string> variables)
        {
            foreach (ExpressionNode argument in _arguments)
            {
                argument.CollectVariables(variables);
            }
        }
    }
}
