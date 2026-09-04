using ModelScript.Localization;
using ModelScript.Presentation.PropertyGrid.Editors;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Models
{
    /// <summary>
    /// Centrally maintained named expression. Command properties can be filled directly with a value, a parameter name, or an expression.
    /// </summary>
    public sealed class ScriptExpressionInfo : IScriptRuntimeValueScope
    {
        [LocalizedDisplayName("DisplayName_Name"), LocalizedCategory("Category_Expression")]
        [ReadOnly(true)]
        [PropertyGridOrder(10)]
        public string Name { get; set; }

        [LocalizedDisplayName("DisplayName_ExpressionType"), LocalizedCategory("Category_Expression")]
        [TypeConverter(typeof(EnumTypeConverter))]
        [PropertyGridOrder(20)]
        public ParameterTypeEnum ExpressionType { get; set; } = ParameterTypeEnum.Double;

        [LocalizedDisplayName("DisplayName_Expression"), LocalizedCategory("Category_Expression")]
        [Editor(typeof(ExpressionPropertyEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [PropertyGridOrder(30)]
        public string Expression { get; set; }

        [LocalizedDisplayName("DisplayName_CalculatedValue"), LocalizedCategory("Category_Expression")]
        [ReadOnly(true)]
        [PropertyGridOrder(40)]
        public string CalculatedValue { get; internal set; }

        [Browsable(false)]
        public string ErrorMessage { get; internal set; }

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
    }
}
