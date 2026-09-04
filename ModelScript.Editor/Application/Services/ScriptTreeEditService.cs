using ModelScript.Infrastructure.Helpers;
using ModelScript.Scripting.Models;
using ModelScript.Localization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Left-panel script tree editing service.
    /// Only synchronizes script tree nodes, script files, and clipboard data; does not manage dialogs or window state.
    /// </summary>
    public sealed class ScriptTreeEditService
    {
        private const string DefaultGroupName = "Default";
        private readonly LanguageManager _languageManager = LanguageManager.Instance;
        private readonly StringComparer _nameComparer = StringComparer.OrdinalIgnoreCase;
        private readonly ScriptNameService _fallbackNameService = new();

        private string T(string key, params object[] args) => _languageManager.GetString(key, args);

        public static TreeViewItem EnsureRoot(TreeView treeView)
        {
            if (treeView == null)
                return null;

            TreeViewItem root = treeView.Items.OfType<TreeViewItem>().FirstOrDefault();
            if (root != null)
                return root;

            root = new TreeViewItem
            {
                Tag = "ScriptsRoot",
                FontWeight = FontWeights.Bold
            };
            TreeNodeHeaderService.SetHeader(root, LanguageManager.Instance.GetString("Scripts"), false);
            treeView.Items.Add(root);
            return root;
        }

        private TreeViewItem GetRoot(TreeView treeView)
        {
            TreeViewItem root = EnsureRoot(treeView);
            if (root != null && string.Equals(root.Tag as string, "ScriptsRoot", StringComparison.Ordinal))
                TreeNodeHeaderService.SetHeader(root, _languageManager.GetString("Scripts"), false);
            return root;
        }

        public string GenerateNewScriptName(TreeView treeView, ScriptNameService nameService)
        {
            TreeViewItem root = GetRoot(treeView);
            IEnumerable<string> names = root == null
                ? Enumerable.Empty<string>()
                : GetAllScriptNodes(root)
                    .Select(TreeNodeHeaderService.GetText)
                    .Where(x => !string.IsNullOrWhiteSpace(x));

            return (nameService ?? _fallbackNameService).GenerateScriptName(names);
        }

        public TreeViewItem CreateScript(TreeView treeView, TreeViewItem selectedNode, string scriptName)
        {
            if (string.IsNullOrWhiteSpace(scriptName))
                return null;

            TreeViewItem root = GetRoot(treeView);
            if (root == null)
                return null;

            TreeViewItem groupNode = ResolveTargetGroupNode(treeView, selectedNode);
            string groupName = groupNode == root ? DefaultGroupName : BuildFullGroupName(treeView, groupNode);

            ScriptInfo script = new ScriptInfo
            {
                Name = scriptName.Trim(),
                Group = groupName
            };
            ScriptModelContextService.Normalize(script);
            ScriptHelper.SaveToJson(script);

            TreeViewItem node = new TreeViewItem
            {
                Tag = script
            };
            TreeNodeHeaderService.SetHeader(node, script.Name);

            groupNode.Items.Add(node);
            groupNode.IsExpanded = true;
            node.IsSelected = true;
            return node;
        }

        public TreeViewItem CreateGroup(TreeView treeView, string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName))
                return null;

            TreeViewItem root = GetRoot(treeView);
            if (root == null)
                return null;

            string finalName = groupName.Trim();
            TreeViewItem existing = root.Items.OfType<TreeViewItem>()
                .FirstOrDefault(item => item.Tag == null && _nameComparer.Equals(TreeNodeHeaderService.GetText(item), finalName));
            if (existing != null)
            {
                existing.IsSelected = true;
                return existing;
            }

            TreeViewItem groupNode = new TreeViewItem();
            TreeNodeHeaderService.SetHeader(groupNode, finalName);
            root.Items.Add(groupNode);
            root.IsExpanded = true;
            groupNode.IsSelected = true;
            return groupNode;
        }

        public bool RenameNode(TreeView treeView, TreeViewItem selectedNode, string newName, Action<string> onError)
        {
            if (treeView == null || selectedNode == null || string.IsNullOrWhiteSpace(newName))
                return false;

            string finalName = newName.Trim();
            TreeViewItem root = GetRoot(treeView);
            ScriptInfo script = selectedNode.Tag as ScriptInfo;
            if (script != null)
            {
                bool duplicate = GetAllScriptNodes(root)
                    .Any(x => !ReferenceEquals(x, selectedNode)
                        && _nameComparer.Equals(TreeNodeHeaderService.GetText(x), finalName));
                if (duplicate)
                {
                    onError?.Invoke(T("Validation_ScriptNameExists", finalName));
                    return false;
                }

                script.Name = finalName;
                TreeNodeHeaderService.SetHeader(selectedNode, finalName);
                ScriptModelContextService.Normalize(script);
                return true;
            }

            if (selectedNode.Parent is ItemsControl parent
                && parent.Items.OfType<TreeViewItem>().Any(x => !ReferenceEquals(x, selectedNode)
                    && x.Tag == null
                    && _nameComparer.Equals(TreeNodeHeaderService.GetText(x), finalName)))
            {
                onError?.Invoke(T("Validation_GroupNameExists", finalName));
                return false;
            }

            string oldName = TreeNodeHeaderService.GetText(selectedNode);
            TreeNodeHeaderService.SetHeader(selectedNode, finalName);
            if (TryRefreshGroupPathForDescendantScripts(treeView, selectedNode, onError))
                return true;

            TreeNodeHeaderService.SetHeader(selectedNode, oldName);
            return false;
        }

        public bool DeleteNode(TreeViewItem selectedNode, Action<string> onError) =>
            DeleteNodes(selectedNode == null ? Array.Empty<TreeViewItem>() : new[] { selectedNode }, onError);

        public bool DeleteNodes(IEnumerable<TreeViewItem> selectedNodes, Action<string> onError)
        {
            List<TreeViewItem> nodes = TreeNodeHeaderService.RemoveDescendantsOfSelected(selectedNodes)
                .Where(x => x != null && !string.Equals(x.Tag as string, "ScriptsRoot", StringComparison.Ordinal))
                .ToList();
            if (nodes.Count == 0)
            {
                onError?.Invoke(T("Tree_CannotDeleteRoot"));
                return false;
            }

            List<ScriptInfo> scripts = nodes
                .SelectMany(GetScriptInfos)
                .Where(x => x != null)
                .GroupBy(x => x.Id, _nameComparer)
                .Select(x => x.First())
                .ToList();

            if (!MoveScriptFilesToTrash(scripts, onError))
                return false;

            foreach (TreeViewItem node in nodes)
            {
                if (node.Parent is ItemsControl parent)
                    parent.Items.Remove(node);
            }
            return true;
        }

        public static void CopyNode(TreeViewItem selectedNode, ScriptClipboardService clipboardService)
        {
            if (clipboardService == null)
                return;

            clipboardService.Set(selectedNode == null ? null : selectedNode.Tag ?? selectedNode);
        }

        public bool PasteNode(TreeView treeView, TreeViewItem selectedNode, ScriptClipboardService clipboardService, ScriptNameService nameService, Action<string> onError)
        {
            if (treeView == null || clipboardService == null || !clipboardService.HasValue)
                return false;

            TreeViewItem root = GetRoot(treeView);
            TreeViewItem targetGroup = ResolveTargetGroupNode(treeView, selectedNode);
            if (targetGroup == null)
                return false;

            if (clipboardService.Is<ScriptInfo>())
            {
                ScriptInfo newScript = clipboardService.Clone<ScriptInfo>();
                if (newScript == null)
                    return false;

                newScript.Id = Guid.NewGuid().ToString("N");
                newScript.Name = GenerateNewScriptName(treeView, nameService);
                newScript.Group = targetGroup == root ? DefaultGroupName : BuildFullGroupName(treeView, targetGroup);
                ScriptModelContextService.Normalize(newScript);
                try
                {
                    ScriptHelper.SaveToJson(newScript);
                }
                catch (Exception ex)
                {
                    onError?.Invoke(T("Tree_PasteSaveFailed", ex.Message));
                    return false;
                }

                TreeViewItem node = new TreeViewItem
                {
                    Tag = newScript
                };
                TreeNodeHeaderService.SetHeader(node, newScript.Name);
                targetGroup.Items.Add(node);
                targetGroup.IsExpanded = true;
                node.IsSelected = true;
                return true;
            }

            TreeViewItem groupNode = clipboardService.Get<TreeViewItem>();
            if (groupNode != null && groupNode.Tag == null)
            {
                HashSet<string> reservedNames = CollectScriptNames(root);
                TreeViewItem newNode = CloneGroupNode(groupNode, nameService ?? _fallbackNameService, reservedNames);
                string copiedGroupName = GenerateUniqueGroupName(targetGroup, TreeNodeHeaderService.GetText(newNode));
                TreeNodeHeaderService.SetHeader(newNode, copiedGroupName);
                targetGroup.Items.Add(newNode);
                targetGroup.IsExpanded = true;
                newNode.IsSelected = true;
                if (!TryRefreshGroupPathForDescendantScripts(treeView, newNode, onError))
                {
                    targetGroup.Items.Remove(newNode);
                    return false;
                }
                return true;
            }

            return false;
        }

        public TreeViewItem AddOrSelectScript(TreeView treeView, ScriptInfo script)
        {
            if (treeView == null || script == null)
                return null;

            TreeViewItem root = GetRoot(treeView);
            string groupPath = string.IsNullOrWhiteSpace(script.Group) ? DefaultGroupName : script.Group;
            TreeViewItem group = EnsureGroupPath(root, groupPath);
            TreeViewItem existing = FindScriptNode(root, script.Id);
            if (existing != null)
            {
                existing.Tag = script;
                TreeNodeHeaderService.SetHeader(existing, script.Name);
                if (!ReferenceEquals(existing.Parent, group))
                {
                    if (existing.Parent is ItemsControl oldParent)
                        oldParent.Items.Remove(existing);
                    InsertSorted(group, existing);
                }
                group.IsExpanded = true;
                existing.IsSelected = true;
                return existing;
            }

            TreeViewItem node = new TreeViewItem { Tag = script };
            TreeNodeHeaderService.SetHeader(node, script.Name);
            InsertSorted(group, node);
            root.IsExpanded = true;
            group.IsExpanded = true;
            node.IsSelected = true;
            return node;
        }

        private TreeViewItem FindScriptNode(TreeViewItem parent, string scriptId)
        {
            if (parent == null || string.IsNullOrWhiteSpace(scriptId))
                return null;

            foreach (TreeViewItem child in parent.Items.OfType<TreeViewItem>())
            {
                if (child.Tag is ScriptInfo script && _nameComparer.Equals(script.Id, scriptId))
                    return child;

                TreeViewItem nested = FindScriptNode(child, scriptId);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static TreeViewItem EnsureGroupPath(TreeViewItem root, string groupPath)
        {
            TreeViewItem parent = root;
            foreach (string raw in (groupPath ?? DefaultGroupName).Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string name = raw.Trim();
                if (name.Length == 0)
                    continue;

                TreeViewItem next = parent.Items.OfType<TreeViewItem>()
                    .FirstOrDefault(item => item.Tag == null && string.Equals(TreeNodeHeaderService.GetText(item), name, StringComparison.OrdinalIgnoreCase));
                if (next == null)
                {
                    next = new TreeViewItem();
                    TreeNodeHeaderService.SetHeader(next, name);
                    parent.Items.Add(next);
                }
                parent = next;
            }
            return parent;
        }

        private static void InsertSorted(TreeViewItem parent, TreeViewItem node)
        {
            string name = TreeNodeHeaderService.GetText(node) ?? string.Empty;
            int index = 0;
            while (index < parent.Items.Count)
            {
                if (parent.Items[index] is TreeViewItem current && current.Tag is ScriptInfo)
                {
                    string currentName = TreeNodeHeaderService.GetText(current) ?? string.Empty;
                    if (string.Compare(currentName, name, StringComparison.OrdinalIgnoreCase) > 0)
                        break;
                }
                index++;
            }
            parent.Items.Insert(index, node);
        }

        public static string BuildFullGroupName(TreeView treeView, TreeViewItem node)
        {
            if (treeView == null || node == null)
                return string.Empty;

            List<string> parts = new List<string>();
            TreeViewItem root = treeView.Items.OfType<TreeViewItem>().FirstOrDefault();
            TreeViewItem current = node;

            while (current != null && current != root)
            {
                string text = TreeNodeHeaderService.GetText(current);
                if (!string.IsNullOrWhiteSpace(text))
                    parts.Insert(0, text);
                current = current.Parent as TreeViewItem;
            }

            return string.Join(",", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        private bool TryRefreshGroupPathForDescendantScripts(
            TreeView treeView,
            TreeViewItem groupNode,
            Action<string> onError)
        {
            if (treeView == null || groupNode == null)
                return false;

            var updates = new List<(ScriptInfo Live, string NewGroup, string Path, bool Existed, ScriptInfo Original, ScriptInfo Persisted)>();

            foreach (TreeViewItem scriptNode in GetAllScriptNodes(groupNode))
            {
                ScriptInfo live = scriptNode.Tag as ScriptInfo;
                if (live == null)
                    continue;

                TreeViewItem parentGroup = scriptNode.Parent as TreeViewItem;
                string newGroup = parentGroup == null ? DefaultGroupName : BuildFullGroupName(treeView, parentGroup);
                if (string.IsNullOrWhiteSpace(newGroup))
                    newGroup = DefaultGroupName;

                string path = Path.Combine(ScriptStoragePaths.GetScriptLibraryPath(), live.Id + ScriptStoragePaths.ScriptExtension);
                bool existed = File.Exists(path);
                ScriptInfo original = null;
                ScriptInfo persisted;
                if (existed)
                {
                    original = ScriptHelper.ReadFromJson(path, out string readError);
                    if (original == null)
                    {
                        onError?.Invoke(T("Tree_GroupPersistFailed", readError ?? path));
                        return false;
                    }
                    persisted = ScriptObjectCloneService.CloneScript(original);
                }
                else
                {
                    persisted = ScriptObjectCloneService.CloneScript(live);
                }

                if (persisted == null)
                {
                    onError?.Invoke(T("Tree_GroupPersistFailed", path));
                    return false;
                }

                persisted.Group = newGroup;
                ScriptModelContextService.Normalize(persisted);
                updates.Add((live, newGroup, path, existed, original, persisted));
            }

            int savedCount = 0;
            try
            {
                foreach (var update in updates)
                {
                    ScriptHelper.SaveToJson(update.Persisted);
                    savedCount++;
                }
            }
            catch (Exception ex)
            {
                for (int i = savedCount - 1; i >= 0; i--)
                {
                    var update = updates[i];
                    try
                    {
                        if (update.Existed && update.Original != null)
                            ScriptHelper.SaveToJson(update.Original);
                        else if (File.Exists(update.Path))
                            File.Delete(update.Path);
                    }
                    catch
                    {
                        // Preserve the primary persistence error; rollback is best effort.
                    }
                }

                onError?.Invoke(T("Tree_GroupPersistFailed", ex.Message));
                return false;
            }

            foreach (var update in updates)
            {
                update.Live.Group = update.NewGroup;
                ScriptModelContextService.Normalize(update.Live);
            }

            return true;
        }

        private TreeViewItem ResolveTargetGroupNode(TreeView treeView, TreeViewItem selectedNode)
        {
            TreeViewItem root = GetRoot(treeView);
            if (selectedNode == null)
                return root;

            if (selectedNode.Tag == null)
                return selectedNode;

            TreeViewItem parentGroup = selectedNode.Parent as TreeViewItem;
            return parentGroup ?? root;
        }

        private TreeViewItem CloneGroupNode(
            TreeViewItem sourceNode,
            ScriptNameService nameService,
            HashSet<string> reservedNames)
        {
            string header = TreeNodeHeaderService.GetText(sourceNode);
            if (string.IsNullOrWhiteSpace(header))
                header = T("Menu_Group");

            TreeViewItem newNode = new TreeViewItem();
            TreeNodeHeaderService.SetHeader(newNode, header);

            foreach (TreeViewItem child in sourceNode.Items.OfType<TreeViewItem>())
            {
                ScriptInfo childScript = child.Tag as ScriptInfo;
                if (childScript != null)
                {
                    ScriptInfo newScript = ScriptObjectCloneService.CloneScript(childScript);
                    if (newScript == null)
                        continue;

                    newScript.Id = Guid.NewGuid().ToString("N");
                    newScript.Name = nameService.GenerateScriptName(reservedNames);
                    reservedNames.Add(newScript.Name);
                    ScriptModelContextService.Normalize(newScript);

                    TreeViewItem newScriptNode = new TreeViewItem { Tag = newScript };
                    TreeNodeHeaderService.SetHeader(newScriptNode, newScript.Name);
                    newNode.Items.Add(newScriptNode);
                }
                else
                {
                    newNode.Items.Add(CloneGroupNode(child, nameService, reservedNames));
                }
            }

            return newNode;
        }

        private static string GenerateUniqueGroupName(TreeViewItem parent, string baseName)
        {
            string seed = string.IsNullOrWhiteSpace(baseName)
                ? LanguageManager.Instance.GetString("Menu_Group")
                : baseName.Trim();

            HashSet<string> names = new HashSet<string>(
                parent.Items.OfType<TreeViewItem>()
                    .Where(x => x.Tag == null)
                    .Select(TreeNodeHeaderService.GetText)
                    .Where(x => !string.IsNullOrWhiteSpace(x)),
                StringComparer.OrdinalIgnoreCase);

            string candidate = seed;
            int index = 2;
            while (names.Contains(candidate))
            {
                candidate = seed + index;
                index++;
            }

            return candidate;
        }

        private HashSet<string> CollectScriptNames(TreeViewItem root)
        {
            return new HashSet<string>(
                GetAllScriptNodes(root)
                    .Select(TreeNodeHeaderService.GetText)
                    .Where(x => !string.IsNullOrWhiteSpace(x)),
                _nameComparer);
        }

        private bool MoveScriptFilesToTrash(IReadOnlyList<ScriptInfo> scripts, Action<string> onError)
        {
            var operations = new List<(string Source, string Destination)>();
            var moved = new List<(string Source, string Destination)>();

            try
            {
                string trashDir = ScriptStoragePaths.GetTrashPath();
                Directory.CreateDirectory(trashDir);

                foreach (ScriptInfo script in scripts ?? Array.Empty<ScriptInfo>())
                {
                    if (script == null || string.IsNullOrWhiteSpace(script.Id))
                        continue;

                    string source = Path.Combine(
                        ScriptStoragePaths.GetScriptLibraryPath(),
                        script.Id + ScriptStoragePaths.ScriptExtension);
                    if (!File.Exists(source))
                        continue;

                    operations.Add((source, CreateUniqueTrashPath(trashDir, script.Id)));
                }

                foreach ((string source, string destination) in operations)
                {
                    File.Move(source, destination);
                    moved.Add((source, destination));
                }

                return true;
            }
            catch (Exception ex)
            {
                for (int i = moved.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        if (File.Exists(moved[i].Destination) && !File.Exists(moved[i].Source))
                            File.Move(moved[i].Destination, moved[i].Source);
                    }
                    catch
                    {
                        // Best-effort rollback; the original failure is reported to the caller.
                    }
                }

                onError?.Invoke(T("Tree_RecycleFailed", ex.Message));
                return false;
            }
        }

        private static string CreateUniqueTrashPath(string trashDir, string scriptId)
        {
            string extension = ScriptStoragePaths.ScriptExtension;
            string path = Path.Combine(trashDir, scriptId + extension);
            if (!File.Exists(path))
                return path;

            string stamp = DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            int suffix = 1;
            do
            {
                path = Path.Combine(trashDir, scriptId + "_" + stamp + "_" + suffix + extension);
                suffix++;
            }
            while (File.Exists(path));

            return path;
        }

        private static IEnumerable<ScriptInfo> GetScriptInfos(TreeViewItem parent)
        {
            if (parent == null)
                yield break;

            ScriptInfo script = parent.Tag as ScriptInfo;
            if (script != null)
                yield return script;

            foreach (TreeViewItem child in parent.Items.OfType<TreeViewItem>())
            {
                foreach (ScriptInfo item in GetScriptInfos(child))
                    yield return item;
            }
        }

        private static IEnumerable<TreeViewItem> GetAllScriptNodes(TreeViewItem parent)
        {
            if (parent == null)
                yield break;

            foreach (TreeViewItem child in parent.Items.OfType<TreeViewItem>())
            {
                if (child.Tag is ScriptInfo)
                    yield return child;

                foreach (TreeViewItem grandChild in GetAllScriptNodes(child))
                    yield return grandChild;
            }
        }
    }
}
