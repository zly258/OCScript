using ModelScript.Application.Services;
using ModelScript.Presentation.Dialogs;
using ModelScript.Presentation.Windows;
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
            if (dialog.Accepted && !string.IsNullOrWhiteSpace(dialog.NavigateId) && owner is ModelEditorWindow editorWindow)
            {
                object referenceOwner = context.Instance;
                string referenceId = dialog.NavigateId;
                editorWindow.Dispatcher.BeginInvoke(new Action(() => editorWindow.NavigateToCommandReference(referenceOwner, referenceId)));
            }
            return dialog.Accepted ? dialog.SelectedIds.ToList() : value;
        }
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) => UITypeEditorEditStyle.Modal;
    }
}
