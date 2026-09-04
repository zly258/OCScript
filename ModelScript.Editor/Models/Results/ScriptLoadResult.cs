using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;

namespace ModelScript.Models.Results
{
    public sealed class ScriptLoadResult
    {
        public List<ScriptInfo> Scripts { get; } = new List<ScriptInfo>();
        public List<ScriptLoadError> Errors { get; } = new List<ScriptLoadError>();
    }

    public sealed class ScriptLoadError
    {
        public string FilePath { get; set; }
        public string Message { get; set; }
        public Exception Exception { get; set; }
    }
}
