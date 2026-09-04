using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Expressions.Parameters
{
    /// <summary>
    /// Result of evaluating a parameter list.
    /// </summary>
    public sealed class ParameterEvaluationResult
    {
        public ParameterEvaluationResult()
        {
            Values = new Dictionary<string, object>();
            Errors = new List<ParameterEvaluationError>();
        }

        public bool Success
        {
            get { return Errors.Count == 0; }
        }

        public Dictionary<string, object> Values { get; private set; }

        public List<ParameterEvaluationError> Errors { get; private set; }

        public string ErrorMessage
        {
            get { return string.Join("\r\n", Errors.Select(x => x.ToString()).ToArray()); }
        }
    }
}

