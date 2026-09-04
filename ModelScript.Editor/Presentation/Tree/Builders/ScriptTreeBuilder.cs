using ModelScript.Scripting.Common;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ModelScript.Presentation.Tree.Builders
{
    /// <summary>
    /// Left-panel script tree builder.
    /// </summary>
    public sealed class ScriptTreeBuilder
    {
        public static TreeViewItem Build(TreeView treeView, IList<ScriptInfo> scripts)
        {
            treeView.Items.Clear();

            TreeViewItem rootNode = new TreeViewItem
            {
                Tag = "ScriptsRoot",
                FontWeight = FontWeights.Bold
            };
            TreeNodeHeaderService.SetSingleColumnHeader(rootNode, ModelScript.Localization.LanguageManager.Instance.GetString("Scripts"), false);
            treeView.Items.Add(rootNode);

            SortedDictionary<string, List<ScriptInfo>> scriptDict = new SortedDictionary<string, List<ScriptInfo>>();
            foreach (ScriptInfo scriptInfo in scripts ?? new List<ScriptInfo>())
            {
                string group = string.IsNullOrWhiteSpace(scriptInfo.Group) ? "Default" : scriptInfo.Group;
                if (!scriptDict.ContainsKey(group))
                    scriptDict[group] = new List<ScriptInfo>();
                scriptDict[group].Add(scriptInfo);
            }

            Dictionary<string, TreeViewItem> nodeDict = new Dictionary<string, TreeViewItem>();
            foreach (string groupName in scriptDict.Keys)
            {
                EnsureGroupNode(rootNode, nodeDict, groupName);
            }

            FileNameComparer fileNameComparer = new FileNameComparer();
            foreach (string key in scriptDict.Keys)
            {
                scriptDict[key].Sort((x, y) => fileNameComparer.Compare(x.Name, y.Name));

                TreeViewItem groupNode;
                if (!nodeDict.TryGetValue(key, out groupNode))
                {
                    groupNode = new TreeViewItem();
                    TreeNodeHeaderService.SetSingleColumnHeader(groupNode, key, true);
                    rootNode.Items.Add(groupNode);
                    nodeDict[key] = groupNode;
                }

                foreach (ScriptInfo scriptInfo in scriptDict[key])
                {
                    TreeViewItem scriptItem = new TreeViewItem
                    {
                        Tag = scriptInfo
                    };
                    TreeNodeHeaderService.SetSingleColumnHeader(scriptItem, scriptInfo.Name, true);
                    groupNode.Items.Add(scriptItem);
                }
            }

            rootNode.IsExpanded = true;
            return rootNode;
        }

        private static TreeViewItem EnsureGroupNode(TreeViewItem rootNode, Dictionary<string, TreeViewItem> nodeDict, string groupName)
        {
            List<string> levels = groupName.Contains(',') ? groupName.Split(',').ToList() : new List<string> { groupName };
            TreeViewItem curGroupNode = null;
            string groupKey = string.Empty;

            for (int i = 0; i < levels.Count; i++)
            {
                string level = levels[i];
                groupKey += (string.IsNullOrWhiteSpace(groupKey) ? string.Empty : ",") + level;

                if (nodeDict.TryGetValue(groupKey, out TreeViewItem existingGroup))
                {
                    curGroupNode = existingGroup;
                    continue;
                }

                TreeViewItem groupNode = new TreeViewItem();
                TreeNodeHeaderService.SetSingleColumnHeader(groupNode, level, true);
                if (i == 0)
                    rootNode.Items.Add(groupNode);
                else if (curGroupNode != null)
                    curGroupNode.Items.Add(groupNode);

                nodeDict[groupKey] = groupNode;
                curGroupNode = groupNode;
            }

            return curGroupNode;
        }
    }
}
