using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Runtime;
using System.Collections.Generic;

namespace ModelScript.Scripting.Transforms
{
    public sealed class DiscreteArrayCommand : ArrayCommand, IScriptNestedValueScopeProvider
    {
        private List<PointString> _offsets = new()
        {
            new PointString { X = "100", Y = "0", Z = "0" }
        };

        [LocalizedDisplayName("DisplayName_DiscreteOffsets"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(100)]
        public List<PointString> Offsets
        {
            get { Sync(); return _offsets; }
            set { _offsets = value ?? new List<PointString>(); Sync(); }
        }

        public IEnumerable<IScriptRuntimeValueScope> GetNestedValueScopes()
        {
            for (int index = 0; index < _offsets.Count; index++)
            {
                _offsets[index] ??= new PointString();
                yield return _offsets[index];
            }
        }

        private void Sync()
        {
            for (int i = 0; i < _offsets.Count; i++)
            {
                _offsets[i] ??= new PointString();
                _offsets[i].ScriptId = ScriptId;
                _offsets[i].RuntimeScriptParameterInfos = RuntimeScriptParameterInfos;
                _offsets[i].RuntimeScriptExpressionInfos = RuntimeScriptExpressionInfos;
            }
        }
    }
}
