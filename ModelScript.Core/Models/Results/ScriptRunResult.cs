namespace ModelScript.Models.Results
{
    /// <summary>
    /// Script run result.
    /// </summary>
    public sealed class ScriptRunResult
    {
        private ScriptRunResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }

        public bool Success { get; private set; }

        public string Message { get; private set; }

        public static ScriptRunResult Ok(string message)
        {
            return new ScriptRunResult(true, message);
        }

        public static ScriptRunResult Fail(string message)
        {
            return new ScriptRunResult(false, message);
        }
    }
}

