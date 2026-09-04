using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Models.Results
{
    /// <summary>
    /// Script validation result.
    /// </summary>
    public sealed class ScriptValidationResult
    {
        public bool Success
        {
            get { return Errors.Count == 0; }
        }

        public List<string> Errors { get; private set; }

        public ScriptValidationResult()
        {
            Errors = new List<string>();
        }

        public void AddError(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
                Errors.Add(message);
        }

        public string GetMessage()
        {
            return string.Join("\r\n", Errors.Distinct());
        }
    }
}

