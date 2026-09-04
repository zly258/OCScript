using ModelScript.Application.Services;
using ModelScript.Presentation.Dialogs;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using System.Windows;

namespace ModelScript.Presentation.PropertyGrid.Editors
{
    public sealed class CommandReferenceCollectionPropertyEditor : UITypeEditor
    {
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            if (context?.Instance == null || context.PropertyDescriptor == null) return value;
            IReadOnlyList<CommandReferenceOption> options = ScriptCommandReferenceService.GetOptions(context.Instance, context.PropertyDescriptor.Name);
            List<string> selected = (value as IEnumerable<string>)?.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? new List<string>();
            CommandReferenceCollectionDialog dialog = new(options, selected);
            Window owner = System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                ?? System.Windows.Application.Current?.MainWindow;
            if (owner != null && !ReferenceEquals(owner, dialog))
                dialog.Owner = owner;
            dialog.ShowDialog();
            return dialog.Accepted ? dialog.SelectedIds.ToList() : value;
        }
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) => UITypeEditorEditStyle.Modal;
    }
}
