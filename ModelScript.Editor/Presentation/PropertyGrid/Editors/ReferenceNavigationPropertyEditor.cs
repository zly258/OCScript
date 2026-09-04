using ModelScript.Application.Services;
using ModelScript.Presentation.Windows;
using System;
using System.Drawing.Design;
using System.Linq;
using System.Windows;

namespace ModelScript.Presentation.PropertyGrid.Editors
{
    internal sealed class ReferenceNavigationPropertyEditor : UITypeEditor
    {
        private readonly ScriptReferenceUsage _usage;

        public ReferenceNavigationPropertyEditor(ScriptReferenceUsage usage)
        {
            _usage = usage ?? throw new ArgumentNullException(nameof(usage));
        }

        public override object EditValue(System.ComponentModel.ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            ModelEditorWindow window = System.Windows.Application.Current?.Windows
                .OfType<ModelEditorWindow>()
                .FirstOrDefault(x => x.IsActive)
                ?? System.Windows.Application.Current?.MainWindow as ModelEditorWindow;

            window?.NavigateToReferenceUsage(_usage);
            return value;
        }

        public override UITypeEditorEditStyle GetEditStyle(System.ComponentModel.ITypeDescriptorContext context) =>
            UITypeEditorEditStyle.Modal;
    }
}
