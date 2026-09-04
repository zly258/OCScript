using ModelScript.Application.Runtime;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Application-level editor session that owns script persistence, runtime values,
    /// library loading and execution. UI code coordinates presentation only.
    /// </summary>
    public sealed class ScriptEditorSession
    {
        private readonly ScriptLibraryService _library;
        private readonly ScriptRunService _run;
        private readonly ScriptValueRuntimeService _values;

        public ScriptHistoryService History { get; } = new();

        public ScriptEditorSession(IScriptExecutionRuntime runtime)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            _library = new ScriptLibraryService();
            _run = new ScriptRunService(runtime);
            _values = new ScriptValueRuntimeService();
        }

        public ScriptLoadResult LoadAll() => _library.LoadAll();

        public void Attach(ScriptInfo script)
        {
            ScriptModelContextService.Normalize(script);
            _values.Attach(script);
        }

        public void RefreshValues() => _values.Refresh();

        public Dictionary<string, object> GetValues() => _values.GetValues();

        public ScriptValidationResult Save(ScriptInfo script)
        {
            ScriptValidationResult result = ScriptSaveService.Save(script);
            if (result.Success)
                _values.Attach(script);
            return result;
        }

        public ScriptRunResult Run(ScriptInfo script)
        {
            Attach(script);
            return _run.Run(script, _values.GetValues());
        }

        public ScriptRunResult Run(ScriptInfo script, IDictionary<string, object> parameterValues)
        {
            ScriptModelContextService.Normalize(script);
            return _run.Run(script, parameterValues);
        }
    }
}
