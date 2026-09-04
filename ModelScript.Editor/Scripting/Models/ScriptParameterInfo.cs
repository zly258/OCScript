using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Models
{
    /// <summary>
    /// Centrally maintained input parameter. Parameters carry user-facing grouping and description metadata;
    /// derived calculations are managed uniformly by ScriptExpressionInfo.
    /// </summary>
    public class ScriptParameterInfo : IScriptRuntimeValueScope
    {
        [LocalizedDisplayName("DisplayName_Name"), LocalizedCategory("Category_Parameter")]
        [ReadOnly(true)]
        [PropertyGridOrder(10)]
        public string Name { get; set; }

        [LocalizedDisplayName("DisplayName_ParameterType"), LocalizedCategory("Category_Parameter")]
        [TypeConverter(typeof(EnumTypeConverter))]
        [PropertyGridOrder(20)]
        public ParameterTypeEnum ParameterType { get; set; }

        [LocalizedDisplayName("DisplayName_DefaultValue"), LocalizedCategory("Category_Parameter")]
        [PropertyGridOrder(30)]
        public string DefaultValue { get; set; }

        [LocalizedDisplayName("DisplayName_Group"), LocalizedCategory("Category_Parameter")]
        [PropertyGridOrder(40)]
        public string Group { get; set; }

        [LocalizedDisplayName("DisplayName_Description"), LocalizedCategory("Category_Parameter")]
        [PropertyGridOrder(50)]
        public string Description { get; set; }

        [Browsable(false)]
        public string ScriptId { get; set; }

        [Browsable(false)]
        public List<ScriptParameterInfo> RuntimeScriptParameterInfos { get; set; }

        [Browsable(false)]
        public List<ScriptExpressionInfo> RuntimeScriptExpressionInfos { get; set; }

        [Browsable(false)]
        public List<ScriptParameterInfo> ScriptParameterInfos => RuntimeScriptParameterInfos ?? new List<ScriptParameterInfo>();

        [Browsable(false)]
        public List<ScriptExpressionInfo> ScriptExpressionInfos => RuntimeScriptExpressionInfos ?? new List<ScriptExpressionInfo>();

        public override string ToString() => Name ?? string.Empty;
    }
}
