using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ModelScript.Presentation.Interaction
{
    /// <summary>
    /// TreeView search/filter service.
    /// </summary>
    public sealed class TreeSearchService
    {
        private readonly StringComparison _comparison = StringComparison.OrdinalIgnoreCase;

        public TreeSearchResult ApplyScriptFilter(TreeView treeView, string keyword)
        {
            TreeSearchResult result = new TreeSearchResult
            {
                HasKeyword = !string.IsNullOrWhiteSpace(keyword)
            };

            if (treeView == null)
                return result;

            TreeViewItem root = null;
            foreach (object item in treeView.Items)
            {
                root = item as TreeViewItem;
                if (root != null)
                    break;
            }

            if (root == null)
                return result;

            List<TreeViewItem> allNodes = EnumerateAll(root).ToList();
            result.TotalCount = allNodes.Count;

            if (!result.HasKeyword)
            {
                foreach (TreeViewItem node in allNodes)
                    node.Visibility = Visibility.Visible;
                root.IsExpanded = true;
                result.MatchCount = allNodes.Count;
                return result;
            }

            string trimmedKeyword = keyword.Trim();
            ApplyFilter(root, trimmedKeyword);
            result.MatchCount = allNodes.Count(node => node.Tag is ScriptInfo && IsMatch(node, trimmedKeyword));
            return result;
        }

        public static IEnumerable<TreeViewItem> EnumerateAll(TreeViewItem parent)
        {
            if (parent == null)
                yield break;

            yield return parent;

            foreach (object childObject in parent.Items)
            {
                TreeViewItem child = childObject as TreeViewItem;
                if (child == null)
                    continue;

                foreach (TreeViewItem node in EnumerateAll(child))
                    yield return node;
            }
        }

        private bool ApplyFilter(TreeViewItem node, string keyword)
        {
            bool selfMatch = IsMatch(node, keyword);
            bool childMatch = false;

            foreach (object childObject in node.Items)
            {
                TreeViewItem child = childObject as TreeViewItem;
                if (child == null)
                    continue;

                if (ApplyFilter(child, keyword))
                    childMatch = true;
            }

            bool show = selfMatch || childMatch;
            node.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            node.IsExpanded = childMatch;
            return show;
        }

        private bool IsMatch(TreeViewItem node, string keyword)
        {
            ScriptInfo script = node.Tag as ScriptInfo;
            if (script != null)
                return !string.IsNullOrWhiteSpace(script.Name) && script.Name.IndexOf(keyword, _comparison) >= 0;

            string header = node.Header == null ? string.Empty : node.Header.ToString();
            return !string.IsNullOrWhiteSpace(header) && header.IndexOf(keyword, _comparison) >= 0;
        }
    }
}
