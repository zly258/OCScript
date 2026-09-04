using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;

namespace ModelScript.Scripting.Commands.Curves
{
    [LocalizedDescription("Description_LineStringCommand")]
    public sealed class LineStringCommand : LineCommand, IScriptNestedValueScopeProvider
    {
        private List<Point2String> _points = new List<Point2String>();

        [LocalizedDisplayName("DisplayName_PointCollection"), LocalizedCategory("Category_Polyline")]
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
