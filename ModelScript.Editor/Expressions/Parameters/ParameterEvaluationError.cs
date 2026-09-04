using ModelScript.Localization;
namespace ModelScript.Expressions.Parameters
{
    /// <summary>
    /// Error information for parameter expression evaluation.
    /// </summary>
    public sealed class ParameterEvaluationError
    {
        public ParameterEvaluationError(string parameterName, string message)
        {
            ParameterName = parameterName;
            Message = message;
        }

        public string ParameterName { get; private set; }

        public string Message { get; private set; }

        public override string ToString()
        {
            if (string.IsNullOrWhiteSpace(ParameterName))
            {
                return Message;
            }

            return LanguageManager.Instance.GetString("Evaluation_ErrorAtParameter", ParameterName, Message);
        }
    }
}

