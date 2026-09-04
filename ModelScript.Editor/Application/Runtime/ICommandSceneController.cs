using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System.Collections.Generic;

namespace ModelScript.Application.Runtime
{
    /// <summary>
    /// Optional runtime contract for command-addressable scene operations and dependency-aware refresh.
    /// Command Id remains the stable link between script structure and viewer objects.
    /// </summary>
    public interface ICommandSceneController
    {
        bool SetCommandVisible(string commandId, bool visible);
        bool IsolateCommand(string commandId);
        void ShowAllCommands();

        ScriptRunResult RefreshCommands(
            ScriptInfo script,
            IDictionary<string, object> parameterValues,
            IEnumerable<string> changedCommandIds);
    }
}
