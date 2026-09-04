using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Curves
{
    [LocalizedDescription("Description_SplineLineCommand")]
    public sealed class SplineLineCommand : LineCommand, IScriptNestedValueScopeProvider
    {
        private List<Point2String> _points = new();

        [LocalizedDisplayName("DisplayName_PointCollection"), LocalizedCategory("Category_Spline")]
        [PropertyGridOrder(100)]
        public List<Point2String> Points
        {
            get
            {
                SyncPointContext();
                return _points;
            }
            set
            {
                _points = value ?? new List<Point2String>();
                SyncPointContext();
            }
        }

        [LocalizedDisplayName("DisplayName_Periodic"), LocalizedCategory("Category_Spline")]
        [TypeConverter(typeof(BooleanTypeConverter))]
        [PropertyGridOrder(110)]
        public bool Periodic { get; set; }

        public IEnumerable<IScriptRuntimeValueScope> GetNestedValueScopes()
        {
            for (int index = 0; index < _points.Count; index++)
            {
                _points[index] ??= new Point2String();
                yield return _points[index];
            }
        }

        private void SyncPointContext()
        {
            for (int index = 0; index < _points.Count; index++)
            {
                _points[index] ??= new Point2String();
                _points[index].ScriptId = ScriptId;
                _points[index].RuntimeScriptParameterInfos = RuntimeScriptParameterInfos;
                _points[index].RuntimeScriptExpressionInfos = RuntimeScriptExpressionInfos;
            }
        }
    }
}
