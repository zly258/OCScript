using ModelScript.Application.Runtime;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using ModelScript.Localization;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Script run service. The editor handles normalization and validation; geometry execution is delegated to the supplied modeling runtime.
    /// </summary>
    public sealed class ScriptRunService
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);
        private readonly ScriptValidator _validator;
        private readonly IScriptExecutionRuntime _runtime;

        public ScriptRunService(ScriptValidator validator, IScriptExecutionRuntime runtime)
        {
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        public ScriptRunResult Run(ScriptInfo script, IDictionary<string, object> parameterValues)
        {
            try
            {
                ScriptModelContextService.Normalize(script);

                ScriptValidationResult validationResult = _validator.ValidateForRun(script);
                if (!validationResult.Success)
                    return ScriptRunResult.Fail(validationResult.GetMessage());

                Stopwatch stopwatch = Stopwatch.StartNew();
                ScriptRunResult result = _runtime.Run(script, parameterValues);
                stopwatch.Stop();

                if (!result.Success)
                    return result;

                return ScriptRunResult.Ok(string.Format(
                    CultureInfo.CurrentCulture,
                    T("Run_Success"),
                    script.Name,
                    _runtime.Name,
                    stopwatch.Elapsed.TotalSeconds));
            }
            catch (Exception ex)
            {
                string scriptName = script == null ? T("Run_NotSelected") : script.Name;
                return ScriptRunResult.Fail(T("Run_Exception", ex.Message, scriptName));
            }
        }
    }
}
