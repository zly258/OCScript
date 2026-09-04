using ModelScript.Infrastructure.Helpers;
using ModelScript.Presentation.Dialogs;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Runtime;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using System.Windows;

namespace ModelScript.Presentation.PropertyGrid.Editors
{
    public sealed class ExpressionPropertyEditor : UITypeEditor
    {
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            if (context?.Instance == null) return value;

            ExpressionScope scope = ResolveScope(context.Instance);
            ScriptExpressionInfo expressionInfo = context.Instance as ScriptExpressionInfo;
            string currentExpressionName = expressionInfo?.Name ?? string.Empty;
            ParameterTypeEnum? targetType = expressionInfo?.ExpressionType;
            string title = !string.IsNullOrWhiteSpace(currentExpressionName)
                ? currentExpressionName
                : context.PropertyDescriptor?.DisplayName ?? context.PropertyDescriptor?.Name ?? string.Empty;

            List<ScriptExpressionInfo> evaluationExpressions = scope.Expressions
                .Where(x => x != null && (string.IsNullOrWhiteSpace(currentExpressionName) || !string.Equals(x.Name, currentExpressionName, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            Dictionary<string, object> values = ParameterHelper.GetScriptValues(scope.Parameters, evaluationExpressions);
            ExpressionEditorDialog dialog = new(
                value?.ToString() ?? string.Empty,
                title,
                currentExpressionName,
                scope.Parameters,
                scope.Expressions,
                values,
                targetType);

            Window owner = System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                ?? System.Windows.Application.Current?.MainWindow;
            if (owner != null && !ReferenceEquals(owner, dialog))
                dialog.Owner = owner;
            dialog.ShowDialog();
            return dialog.Accepted ? dialog.CurrentValue : value;
        }

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) => UITypeEditorEditStyle.Modal;

        private static ExpressionScope ResolveScope(object instance)
        {
            if (instance is not IScriptRuntimeValueScope scope)
                return new ExpressionScope(null, null);

            return new ExpressionScope(
                scope.RuntimeScriptParameterInfos,
                scope.RuntimeScriptExpressionInfos);
        }

        private sealed class ExpressionScope
        {
            public ExpressionScope(IEnumerable<ScriptParameterInfo> parameters, IEnumerable<ScriptExpressionInfo> expressions)
            {
                Parameters = (parameters ?? Enumerable.Empty<ScriptParameterInfo>()).Where(x => x != null).ToList();
                Expressions = (expressions ?? Enumerable.Empty<ScriptExpressionInfo>()).Where(x => x != null).ToList();
            }

            public List<ScriptParameterInfo> Parameters { get; }
            public List<ScriptExpressionInfo> Expressions { get; }
        }
    }
}
