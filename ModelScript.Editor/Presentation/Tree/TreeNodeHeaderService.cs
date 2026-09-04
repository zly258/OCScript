using ModelScript.Localization;
using ModelScript.Presentation.Tree.Models;
using ModelScript.Scripting;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Controls;

namespace ModelScript.Presentation.Tree
{
    public static class TreeNodeHeaderService
    {
        private static readonly ConditionalWeakTable<TreeNodeHeader, TreeViewItem> HeaderOwners = new();
        private static int _checkCascadeDepth;

        public static void SetHeader(TreeViewItem item, string text) => SetHeaderCore(item, text, true, true);
        public static void SetHeader(TreeViewItem item, string text, bool isCheckable) => SetHeaderCore(item, text, isCheckable, true);
        public static void SetSingleColumnHeader(TreeViewItem item, string text, bool isCheckable) => SetHeaderCore(item, text, isCheckable, false);

        private static void SetHeaderCore(TreeViewItem item, string text, bool isCheckable, bool showType)
        {
            if (item == null) return;
            string name = text ?? string.Empty;
            string type = showType ? GetTypeText(item.Tag) : string.Empty;
            if (item.Header is TreeNodeHeader header)
            {
                header.NameText = name;
                header.TypeText = type;
                header.IsCheckable = isCheckable;
                BindOwner(item, header);
                return;
            }

            TreeNodeHeader created = new(name, isCheckable) { TypeText = type };
            item.Header = created;
            BindOwner(item, created);
        }

        public static string GetText(TreeViewItem item) =>
            item?.Header is TreeNodeHeader header ? header.NameText : item?.Header?.ToString() ?? string.Empty;

        public static bool IsChecked(TreeViewItem item) =>
            item?.Header is TreeNodeHeader header && header.IsCheckable && header.IsChecked;

        public static void SetChecked(TreeViewItem item, bool value)
        {
            if (item?.Header is TreeNodeHeader header && header.IsCheckable)
                header.IsChecked = value;
        }

        public static IReadOnlyList<TreeViewItem> GetCheckedItems(TreeView treeView)
        {
            if (treeView == null) return new List<TreeViewItem>();
            return treeView.Items.OfType<TreeViewItem>()
                .SelectMany(EnumerateSelfAndDescendants)
                .Where(IsChecked)
                .ToList();
        }

        public static IEnumerable<TreeViewItem> EnumerateSelfAndDescendants(TreeViewItem item)
        {
            if (item == null) yield break;
            yield return item;
            foreach (TreeViewItem child in item.Items.OfType<TreeViewItem>())
            {
                foreach (TreeViewItem nested in EnumerateSelfAndDescendants(child))
                    yield return nested;
            }
        }

        public static IReadOnlyList<TreeViewItem> RemoveDescendantsOfSelected(IEnumerable<TreeViewItem> items)
        {
            HashSet<TreeViewItem> selected = new((items ?? Enumerable.Empty<TreeViewItem>()).Where(x => x != null));
            return selected.Where(item => !HasSelectedAncestor(item, selected)).ToList();
        }

        private static string GetTypeText(object value)
        {
            return value switch
            {
                ScriptShapeRootInfo => T("Node_Shapes", "Shape"),
                ScriptInfo => T("ScriptType_Model", "Model"),
                ScriptParameterInfo => T("Category_Parameter", "Parameter"),
                ScriptExpressionInfo => T("Category_Expression", "Expression"),
                ScriptPlacementPoint => T("Category_PlacementPoint", "Placement"),
                BaseTransformCommand transform => GetTransformType(transform),
                BaseCommand command => GetCommandType(command),
                string s when string.Equals(s, "ParametersRoot", StringComparison.OrdinalIgnoreCase) => T("Node_Parameters", "Parameter"),
                string s when string.Equals(s, "ExpressionsRoot", StringComparison.OrdinalIgnoreCase) => T("Node_Expressions", "Expression"),
                string s when string.Equals(s, "ScriptsRoot", StringComparison.OrdinalIgnoreCase) => T("Scripts", "Scripts"),
                _ => T("Category_Group", "Group")
            };
        }

        private static string GetCommandType(BaseCommand command)
        {
            CommandDescriptor descriptor = ScriptCommandFactory.GetCommandDescriptor(command.GetType());
            string type = descriptor == null ? string.Empty : LanguageManager.Instance.GetString(descriptor.DisplayNameKey);
            return string.IsNullOrWhiteSpace(type) || string.Equals(type, descriptor?.DisplayNameKey, StringComparison.Ordinal)
                ? command.GetType().Name.Replace("Command", string.Empty, StringComparison.Ordinal)
                : type;
        }

        private static string GetTransformType(BaseTransformCommand transform)
        {
            CommandDescriptor descriptor = ScriptCommandFactory.GetTransformDescriptor(transform.GetType());
            string type = descriptor == null ? string.Empty : LanguageManager.Instance.GetString(descriptor.DisplayNameKey);
            return string.IsNullOrWhiteSpace(type) || string.Equals(type, descriptor?.DisplayNameKey, StringComparison.Ordinal)
                ? transform.GetType().Name.Replace("Command", string.Empty, StringComparison.Ordinal)
                : type;
        }

        private static string T(string key, string fallback)
        {
            string value = LanguageManager.Instance.GetString(key);
            return string.Equals(value, key, StringComparison.Ordinal) ? fallback : value;
        }

        private static void BindOwner(TreeViewItem item, TreeNodeHeader header)
        {
            HeaderOwners.Remove(header);
            HeaderOwners.Add(header, item);
            header.PropertyChanged -= HeaderPropertyChanged;
            header.PropertyChanged += HeaderPropertyChanged;
        }

        private static void HeaderPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_checkCascadeDepth != 0 ||
                e.PropertyName != nameof(TreeNodeHeader.IsChecked) ||
                sender is not TreeNodeHeader header ||
                !header.IsCheckable ||
                !HeaderOwners.TryGetValue(header, out TreeViewItem owner))
                return;

            _checkCascadeDepth++;
            try
            {
                foreach (TreeViewItem child in owner.Items.OfType<TreeViewItem>())
                    SetCheckedRecursive(child, header.IsChecked);
            }
            finally
            {
                _checkCascadeDepth--;
            }
        }

        private static void SetCheckedRecursive(TreeViewItem item, bool value)
        {
            if (item?.Header is TreeNodeHeader header && header.IsCheckable)
                header.IsChecked = value;
            if (item == null) return;
            foreach (TreeViewItem child in item.Items.OfType<TreeViewItem>())
                SetCheckedRecursive(child, value);
        }

        private static bool HasSelectedAncestor(TreeViewItem item, HashSet<TreeViewItem> selected)
        {
            ItemsControl parent = item?.Parent as ItemsControl;
            while (parent is TreeViewItem treeParent)
            {
                if (selected.Contains(treeParent)) return true;
                parent = treeParent.Parent as ItemsControl;
            }
            return false;
        }
    }
}
