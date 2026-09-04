using ModelScript.Application.Services;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Commands;
using System;
using System.Windows.Controls;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private void PropertyGrid_MouseDoubleClick(object sender, System.Windows.Forms.MouseEventArgs e) =>
            NavigateSelectedCommandReference();

        private void PropertyGrid_KeyDown(object sender, System.Windows.Forms.KeyEventArgs e)
        {
            if (e.KeyCode != System.Windows.Forms.Keys.Enter || !NavigateSelectedCommandReference())
                return;

            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private bool NavigateSelectedCommandReference()
        {
            System.ComponentModel.PropertyDescriptor property = _propertyGrid?.SelectedGridItem?.PropertyDescriptor;
            if (property == null ||
                property.PropertyType != typeof(string) ||
                property.Converter is not CommandReferenceTypeConverter ||
                _currentPropertyObject == null)
                return false;

            string id = property.GetValue(_currentPropertyObject) as string;
            return NavigateToCommandReference(_currentPropertyObject, id);
        }

        internal bool NavigateToCommandReference(object owner, string id)
        {
            BaseCommand target = ScriptCommandReferenceService.FindReferencedCommand(owner, id);
            if (target == null)
                return false;

            NavigateToModelObject(target, null, target.Name);
            return true;
        }

        internal void NavigateToReferenceUsage(ScriptReferenceUsage usage)
        {
            if (usage?.Owner == null)
                return;

            NavigateToModelObject(usage.Owner, usage.PropertyName, usage.ToString());
        }

        private void NavigateToModelObject(object target, string propertyName, string statusText)
        {
            if (target == null)
                return;

            TreeViewItem node = FindTreeNodeByTag(TvCommands, target);
            if (node != null)
            {
                ExpandTreeAncestors(node);
                node.IsSelected = true;
                node.BringIntoView();
                node.Focus();
            }
            else
            {
                BindPropertyObject(target);
            }

            SelectPropertyGridMember(propertyName);
            StatusText.Text = statusText ?? string.Empty;
        }

        private static TreeViewItem FindTreeNodeByTag(ItemsControl parent, object target)
        {
            if (parent == null || target == null)
                return null;

            foreach (object child in parent.Items)
            {
                if (child is not TreeViewItem item)
                    continue;

                if (ReferenceEquals(item.Tag, target))
                    return item;

                TreeViewItem nested = FindTreeNodeByTag(item, target);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        private static void ExpandTreeAncestors(TreeViewItem item)
        {
            ItemsControl parent = ItemsControl.ItemsControlFromItemContainer(item);
            while (parent is TreeViewItem parentItem)
            {
                parentItem.IsExpanded = true;
                parent = ItemsControl.ItemsControlFromItemContainer(parentItem);
            }
        }

        private void SelectPropertyGridMember(string propertyName)
        {
            if (_propertyGrid == null || string.IsNullOrWhiteSpace(propertyName))
                return;

            System.Windows.Forms.GridItem current = _propertyGrid.SelectedGridItem;
            if (current == null)
                return;

            while (current.Parent != null)
                current = current.Parent;

            System.Windows.Forms.GridItem target = FindGridItem(current.GridItems, propertyName);
            target?.Select();
        }

        private static System.Windows.Forms.GridItem FindGridItem(
            System.Windows.Forms.GridItemCollection items,
            string propertyName)
        {
            if (items == null)
                return null;

            foreach (System.Windows.Forms.GridItem item in items)
            {
                if (string.Equals(item.PropertyDescriptor?.Name, propertyName, StringComparison.Ordinal))
                    return item;

                System.Windows.Forms.GridItem nested = FindGridItem(item.GridItems, propertyName);
                if (nested != null)
                    return nested;
            }

            return null;
        }
    }
}
