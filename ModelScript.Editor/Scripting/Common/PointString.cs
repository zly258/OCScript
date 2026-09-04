using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Runtime;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Common
{
    [TypeConverter(typeof(PointStringConverter))]
    public class PointString : IScriptRuntimeValueScope
    {
        public PointString()
        {
            X = string.Empty;
            Y = string.Empty;
            Z = string.Empty;
        }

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

        [Browsable(false)]
        public Dictionary<string, object> ScriptParameterValues => ParameterHelper.GetScriptValues(ScriptParameterInfos, ScriptExpressionInfos);

        [TypeConverter(typeof(ModelScript.Presentation.Converters.ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CoordinateX")]
        public string X { get; set; }

        [TypeConverter(typeof(ModelScript.Presentation.Converters.ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CoordinateY")]
        public string Y { get; set; }

        [TypeConverter(typeof(ModelScript.Presentation.Converters.ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CoordinateZ")]
        public string Z { get; set; }

        public override string ToString() => $"({X},{Y},{Z})";
    }
}
