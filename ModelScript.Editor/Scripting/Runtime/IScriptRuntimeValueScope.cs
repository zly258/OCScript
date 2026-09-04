using ModelScript.Scripting.Models;
using System.Collections.Generic;

namespace ModelScript.Scripting.Runtime
{
    /// <summary>
    /// Explicit runtime-only parameter/expression scope attached to editable script objects.
    /// These properties are not part of the persisted document contract.
    /// </summary>
    public interface IScriptRuntimeValueScope
    {
        string ScriptId { get; set; }
        List<ScriptParameterInfo> RuntimeScriptParameterInfos { get; set; }
        List<ScriptExpressionInfo> RuntimeScriptExpressionInfos { get; set; }
    }

    /// <summary>
    /// Exposes nested value objects that require the same runtime scope as their owner.
    /// </summary>
    public interface IScriptNestedValueScopeProvider
    {
        IEnumerable<IScriptRuntimeValueScope> GetNestedValueScopes();
    }
}
