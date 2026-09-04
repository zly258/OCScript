using ModelScript.Infrastructure.Helpers;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Runtime parameter context for the current model, shared by the editor and expression evaluation.
    /// </summary>
    public sealed class ScriptValueRuntimeService
    {
        private ScriptInfo _scriptInfo;
        private Dictionary<string, object> _values;
        private int _valueSignature;
        private bool _hasValueSignature;

        public void Attach(ScriptInfo scriptInfo)
        {
            if (!ReferenceEquals(_scriptInfo, scriptInfo))
            {
                _scriptInfo = scriptInfo;
                _hasValueSignature = false;
            }
            Refresh();
        }

        public void Refresh()
        {
            if (_scriptInfo == null)
            {
                _values = new Dictionary<string, object>();
                _hasValueSignature = false;
                return;
            }

            int signature = ComputeValueSignature(_scriptInfo);
            if (_values != null && _hasValueSignature && signature == _valueSignature)
                return;

            _values = ParameterHelper.GetScriptValues(_scriptInfo.ScriptParameterInfos, _scriptInfo.ScriptExpressions);
            _valueSignature = signature;
            _hasValueSignature = true;
        }

        public Dictionary<string, object> GetValues()
        {
            if (_values == null)
                Refresh();

            return _values ?? new Dictionary<string, object>();
        }

        private static int ComputeValueSignature(ScriptInfo script)
        {
            HashCode hash = new();
            foreach (ScriptParameterInfo parameter in script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
            {
                if (parameter == null) continue;
                hash.Add(parameter.Name, StringComparer.Ordinal);
                hash.Add(parameter.ParameterType);
                hash.Add(parameter.DefaultValue, StringComparer.Ordinal);
            }
            hash.Add(0x53A17);
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions ?? new List<ScriptExpressionInfo>())
            {
                if (expression == null) continue;
                hash.Add(expression.Name, StringComparer.Ordinal);
                hash.Add(expression.ExpressionType);
                hash.Add(expression.Expression, StringComparer.Ordinal);
            }
            return hash.ToHashCode();
        }
    }
}
