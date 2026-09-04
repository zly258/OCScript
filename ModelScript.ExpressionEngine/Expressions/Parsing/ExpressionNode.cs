using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Base class for expression syntax tree nodes.
    /// </summary>
    public abstract class ExpressionNode
    {
        public abstract object Evaluate(ExpressionEvaluationContext context);

        public abstract void CollectVariables(ISet<string> variables);
    }
}
