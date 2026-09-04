using ModelScript.Application.Runtime;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Application-level editor session that owns script validation, persistence, runtime values,
    /// library loading and execution. UI code coordinates presentation only.
    /// </summary>
    public sealed class ScriptEditorSession
    {
        private readonly ScriptValidator _validator;
        private readonly ScriptLibraryService _library;
        private readonly ScriptSaveService _save;
        private readonly ScriptRunService _run;
        private readonly ScriptValueRuntimeService _values;

        public ScriptValidator Validator => _validator;
        public ScriptHistoryService History { get; } = new();
        public ScriptSampleService Samples { get; } = new();

        public ScriptEditorSession(IScriptExecutionRuntime runtime)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            _validator = new ScriptValidator();
            _library = new ScriptLibraryService(_validator);
            _save = new ScriptSaveService(_validator);
            _run = new ScriptRunService(_validator, runtime);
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

        public ScriptValidationResult ValidateForSave(ScriptInfo script) => _validator.ValidateForSave(script);

        public ScriptValidationResult ValidateForRun(ScriptInfo script) => _validator.ValidateForRun(script);

        public ScriptValidationResult Save(ScriptInfo script)
        {
            ScriptValidationResult result = _save.Save(script);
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
