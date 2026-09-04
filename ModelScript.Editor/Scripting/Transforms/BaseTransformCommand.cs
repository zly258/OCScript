using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Command-local transform. It applies to its owning command in list order and never stores target references.</summary>
    public abstract class BaseTransformCommand : IScriptRuntimeValueScope
    {
        [LocalizedDisplayName("DisplayName_Name"), LocalizedCategory("Category_Basic")]
        [PropertyGridOrder(20)]
        public string Name { get; set; }

        [Browsable(false)]
        public string ScriptId { get; set; }

        [Browsable(false)]
        public List<BaseCommand> InputCommands { get; set; }

        [Browsable(false)]
        public List<ScriptParameterInfo> RuntimeScriptParameterInfos { get; set; }

        [Browsable(false)]
        public List<ScriptExpressionInfo> RuntimeScriptExpressionInfos { get; set; }

        [Browsable(false)]
        public List<ScriptParameterInfo> ScriptParameterInfos => RuntimeScriptParameterInfos ?? new List<ScriptParameterInfo>();

        [Browsable(false)]
        public List<ScriptExpressionInfo> ScriptExpressionInfos => RuntimeScriptExpressionInfos ?? new List<ScriptExpressionInfo>();

        [Browsable(false)]
        public Dictionary<string, object> ScriptParameterValues => ParameterHelper.GetScriptValues(ScriptParameterInfos, ScriptExpressionInfos);
    }
}
