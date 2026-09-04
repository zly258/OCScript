using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System.Collections.Generic;

namespace ModelScript.Application.Runtime
{
    /// <summary>
    /// Script execution boundary used by the editor. The editor owns validation and parameter editing;
    /// the registered runtime owns geometry creation and preview.
    /// </summary>
    public interface IScriptExecutionRuntime
    {
        string Name { get; }

        ScriptRunResult Run(ScriptInfo script, IDictionary<string, object> parameterValues);
    }
}
