using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Mirrors the parent command result; the mirror plane orientation is defined by two points.</summary>
    public sealed class MirrorCommand : BaseTransformCommand, IScriptNestedValueScopeProvider
    {
        private PointString _pointStr1 = new();
        private PointString _pointStr2 = new();

        [LocalizedDisplayName("DisplayName_Point1"), LocalizedCategory("Category_Mirror")]
        public PointString PointStr1
        {
            get { SyncPoint(_pointStr1); return _pointStr1; }
            set { _pointStr1 = value ?? new PointString(); SyncPoint(_pointStr1); }
        }

        [LocalizedDisplayName("DisplayName_Point2"), LocalizedCategory("Category_Mirror")]
        public PointString PointStr2
        {
            get { SyncPoint(_pointStr2); return _pointStr2; }
            set { _pointStr2 = value ?? new PointString(); SyncPoint(_pointStr2); }
        }

        [LocalizedDisplayName("DisplayName_Copy"), LocalizedCategory("Category_Mirror")]
        [TypeConverter(typeof(BooleanTypeConverter))]
        public bool IsCopy { get; set; } = true;

        public IEnumerable<IScriptRuntimeValueScope> GetNestedValueScopes()
        {
            yield return _pointStr1;
            yield return _pointStr2;
        }

        private void SyncPoint(PointString point)
        {
            point.ScriptId = ScriptId;
            point.RuntimeScriptParameterInfos = RuntimeScriptParameterInfos;
            point.RuntimeScriptExpressionInfos = RuntimeScriptExpressionInfos;
        }
    }
}
