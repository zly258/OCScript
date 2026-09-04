using ModelScript.Expressions;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Transforms;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Factories;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ModelScript.Application.Services;
using ModelScript.Infrastructure.Helpers;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private void AddParameter()
        {
            ScriptInfo si = GetSelectedScript();
            if (si == null)
                return;

            ScriptModelContextService.Normalize(si);
            EnsureCommandTreeRootNodes();

            string defaultName = _scriptNameService.GenerateParameterName(si.ScriptParameterInfos, si.ScriptExpressions.Select(x => x.Name));
            var paramDialog = new ParameterSettingDialog(defaultName)
            {
                Owner = this
            };

            if (paramDialog.ShowDialog() != true)
                return;

            if (!IsValueNameAvailable(si, paramDialog.ParameterName, null))
            {
                LogWarning(T("Log_NameAlreadyExists", paramDialog.ParameterName));
                return;
            }

            var param = new ScriptParameterInfo
            {
                Name = paramDialog.ParameterName,
                ParameterType = paramDialog.ParameterType,
                DefaultValue = paramDialog.DefaultValue,
                Group = paramDialog.ParameterGroup,
                Description = paramDialog.ParameterDescription,
                ScriptId = si.Id,
                RuntimeScriptParameterInfos = si.ScriptParameterInfos,
                RuntimeScriptExpressionInfos = si.ScriptExpressions
            };

            _commandEditService.AddParameter(si, param);
            var node = _commandTreeNodeFactory.CreateParameterNode(param);
            _paramNode.Items.Add(node);
            _paramNode.IsExpanded = true;
            node.IsSelected = true;
            _session.RefreshValues();
            StatusText.Text = T("Status_ParameterAdded", param.Name);
            MarkDirty();
        }

        private void AddExpression()
        {
            ScriptInfo si = GetSelectedScript();
            if (si == null)
                return;

            ScriptModelContextService.Normalize(si);
            EnsureCommandTreeRootNodes();
            string name = _scriptNameService.GenerateUniqueName(T("DisplayName_Expression"),
                si.ScriptParameterInfos.Select(x => x.Name).Concat(si.ScriptExpressions.Select(x => x.Name)));
            var expression = new ScriptExpressionInfo
            {
                Name = name,
                ExpressionType = ModelScript.Scripting.Enums.ParameterTypeEnum.Double,
                Expression = "0",
                ScriptId = si.Id,
                RuntimeScriptParameterInfos = si.ScriptParameterInfos,
                RuntimeScriptExpressionInfos = si.ScriptExpressions
            };
            _commandEditService.AddExpression(si, expression);
            var node = CommandTreeNodeFactory.CreateExpressionNode(expression);
            _expressionNode.Items.Add(node);
            _expressionNode.IsExpanded = true;
            node.IsSelected = true;
            _session.RefreshValues();
            _propertyGrid?.Refresh();
            AppendLog("INFO", T("Status_ExpressionAdded", expression.Name));
            MarkDirty();
        }

        private static bool IsValueNameAvailable(ScriptInfo script, string name, object except)
        {
            if (script == null || string.IsNullOrWhiteSpace(name))
                return false;

            bool parameterConflict = (script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
                .Any(x => x != null && !ReferenceEquals(x, except) &&
                          string.Equals(x.Name, name, System.StringComparison.OrdinalIgnoreCase));
            bool expressionConflict = (script.ScriptExpressions ?? new List<ScriptExpressionInfo>())
                .Any(x => x != null && !ReferenceEquals(x, except) &&
                          string.Equals(x.Name, name, System.StringComparison.OrdinalIgnoreCase));
            return !parameterConflict && !expressionConflict;
        }

        private void AddCommand(BaseCommand cmd)
        {
            ScriptInfo si = GetSelectedScript();
            if (si == null || cmd == null)
                return;

            ScriptModelContextService.Normalize(si);
            EnsureCommandTreeRootNodes();

            cmd.Name = _scriptNameService.GenerateCommandName(si, cmd);
            cmd.ScriptId = si.Id;
            _commandEditService.AddCommand(si, cmd);

            var node = _commandTreeNodeFactory.CreateCommandNode(cmd);
            _shapeNode.Items.Add(node);
            _shapeNode.IsExpanded = true;
            node.IsSelected = true;
            StatusText.Text = T("Status_CommandAdded", cmd.Name);
            MarkDirty();
        }

        private void AddTransform(BaseTransformCommand transform)
        {
            ScriptInfo script = GetSelectedScript();
            if (script == null || transform == null)
                return;

            ScriptModelContextService.Normalize(script);
            EnsureCommandTreeRootNodes();
            TreeViewItem selectedNode = TvCommands.SelectedItem as TreeViewItem;
            TreeViewItem commandNode = selectedNode?.Tag is BaseCommand ? selectedNode
                : selectedNode?.Tag is BaseTransformCommand ? selectedNode.Parent as TreeViewItem : null;
            BaseCommand owner = commandNode?.Tag as BaseCommand;
            if (owner == null)
            {
                StatusText.Text = T("Status_SelectCommandForTransform");
                return;
            }

            transform.Name = _scriptNameService.GenerateTransformName(script, transform);
            transform.ScriptId = script.Id;
            _commandEditService.AddTransform(script, owner, transform);
            TreeViewItem node = _commandTreeNodeFactory.CreateTransformNode(transform);
            commandNode.Items.Add(node);
            commandNode.IsExpanded = true;
            node.IsSelected = true;
            StatusText.Text = T("Status_TransformAdded", transform.Name);
            MarkDirty();
        }

        private void CreateGroupCommand()
        {
            ScriptInfo script = GetSelectedScript();
            if (script == null)
                return;

            ScriptModelContextService.Normalize(script);
            EnsureCommandTreeRootNodes();

            List<BaseCommand> selectedCommands = TreeNodeHeaderService.GetCheckedItems(TvCommands)
                .Select(x => x?.Tag as BaseCommand)
                .Where(x => x != null)
                .Distinct()
                .ToList();

            if (selectedCommands.Count < 2)
            {
                StatusText.Text = T("Status_SelectCommandsForGroup");
                return;
            }

            GroupCommand group = ScriptCommandFactory.CreateCommand<GroupCommand>();
            group.Name = _scriptNameService.GenerateCommandName(script, group);
            group.CommandIds = selectedCommands.Select(x => x.Id).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(System.StringComparer.OrdinalIgnoreCase).ToList();
            _commandEditService.AddCommand(script, group);
            TreeViewItem node = _commandTreeNodeFactory.CreateCommandNode(group);
            _shapeNode.Items.Add(node);
            _shapeNode.IsExpanded = true;
            node.IsSelected = true;
            StatusText.Text = T("Status_GroupCreated", group.CommandIds.Count);
            MarkDirty();
        }

        private void RenameCommand()
        {
            TreeViewItem selectedNode = TvCommands.SelectedItem as TreeViewItem;
            if (!CanRenameCommandNode(selectedNode))
                return;

            string oldName = GetRawNodeName(selectedNode);
            string input = Prompt(T("Menu_Rename"), T("Prompt_NewName"), oldName);
            if (string.IsNullOrWhiteSpace(input))
                return;

            string finalName = input.Trim();
            if ((selectedNode.Tag is ScriptParameterInfo || selectedNode.Tag is ScriptExpressionInfo) &&
                !ExpressionIdentifier.IsValidName(finalName))
            {
                LogWarning(T("Validation_ValueNameInvalid", finalName));
                return;
            }

            int referenceUpdateCount = 0;
            if (selectedNode.Tag is BaseCommand cmd)
            {
                cmd.Name = finalName;
            }
            else if (selectedNode.Tag is BaseTransformCommand t)
            {
                t.Name = finalName;
            }
            else if (selectedNode.Tag is ScriptParameterInfo p)
            {
                ScriptInfo script = GetSelectedScript();
                if (!IsValueNameAvailable(script, finalName, p))
                {
                    LogWarning(T("Log_NameAlreadyExists", finalName));
                    return;
                }
                string parameterOldName = p.Name;
                p.Name = finalName;
                referenceUpdateCount = ScriptParameterReferenceService.RenameParameterReferences(script, parameterOldName, finalName);
            }
            else if (selectedNode.Tag is ScriptExpressionInfo expression)
            {
                ScriptInfo script = GetSelectedScript();
                if (!IsValueNameAvailable(script, finalName, expression))
                {
                    LogWarning(T("Log_NameAlreadyExists", finalName));
                    return;
                }
                string expressionOldName = expression.Name;
                expression.Name = finalName;
                referenceUpdateCount = ScriptParameterReferenceService.RenameParameterReferences(script, expressionOldName, finalName);
            }
            else if (selectedNode.Tag is ScriptPlacementPoint pp)
            {
                pp.Name = finalName;
            }

            RefreshSelectedTreeHeader();
            _propertyGrid.Refresh();
            _session.RefreshValues();
            StatusText.Text = referenceUpdateCount > 0
                ? T("Status_RenamedWithReferences", finalName, referenceUpdateCount)
                : T("Status_Renamed", finalName);
            MarkDirty();
        }

        private static bool CanRenameCommandNode(TreeViewItem selectedNode)
        {
            if (selectedNode == null || selectedNode.Tag == null)
                return false;

            return selectedNode.Tag is BaseCommand
                || selectedNode.Tag is BaseTransformCommand
                || selectedNode.Tag is ScriptParameterInfo
                || selectedNode.Tag is ScriptExpressionInfo
                || selectedNode.Tag is ScriptPlacementPoint;
        }

        private void DeleteCommandOrTransform()
        {
            ScriptInfo script = GetSelectedScript();
            if (script == null)
                return;

            IReadOnlyList<TreeViewItem> checkedItems = TreeNodeHeaderService.GetCheckedItems(TvCommands);
            List<TreeViewItem> targets = (checkedItems.Count > 0
                    ? checkedItems
                    : new[] { TvCommands.SelectedItem as TreeViewItem }.Where(x => x != null).ToList())
                .Where(IsDeletableModelNode)
                .Distinct()
                .ToList();

            if (targets.Count == 0)
            {
                StatusText.Text = T("Status_SelectModelItemsToDelete");
                return;
            }

            HashSet<object> deletingOwners = new HashSet<object>(targets.Select(x => x.Tag).Where(x => x != null), ReferenceEqualityComparer.Instance);
            List<string> blocked = new List<string>();
            foreach (TreeViewItem target in targets)
            {
                IReadOnlyList<ScriptReferenceUsage> usages = target.Tag switch
                {
                    BaseCommand command => ScriptReferenceInspector.FindCommandReferences(script, command.Id, deletingOwners),
                    ScriptParameterInfo parameter => ScriptReferenceInspector.FindValueReferences(script, parameter.Name, null, deletingOwners),
                    ScriptExpressionInfo expression => ScriptReferenceInspector.FindValueReferences(script, expression.Name, expression, deletingOwners),
                    _ => System.Array.Empty<ScriptReferenceUsage>()
                };

                if (usages.Count == 0)
                    continue;
                string details = string.Join("; ", usages.Select(x => x.ToString()).Distinct());
                blocked.Add(T("Status_DeleteReferencedItem", GetRawNodeName(target), details));
            }

            if (blocked.Count > 0)
            {
                string message = T("Status_DeleteBlockedByReferences", string.Join(System.Environment.NewLine, blocked));
                StatusText.Text = T("Status_DeleteBlocked");
                LogWarning(message);
                MessageBox.Show(this, message, T("Dialog_DeleteBlocked"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string deletedName = targets.Count == 1 ? GetRawNodeName(targets[0]) : string.Empty;
            string deletePrompt = targets.Count == 1
                ? T("Prompt_DeleteSingle", deletedName)
                : T("Prompt_DeleteMultiple", targets.Count);
            if (MessageBox.Show(this, deletePrompt, T("Prompt_DeleteTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                StatusText.Text = T("Status_DeleteCancelledOrFailed");
                return;
            }

            foreach (TreeViewItem target in targets)
            {
                switch (target.Tag)
                {
                    case BaseTransformCommand transform:
                        BaseCommand transformOwner = script.InputCommands?.FirstOrDefault(x => x?.Transforms?.Contains(transform) == true);
                        if (transformOwner != null)
                            _commandEditService.RemoveTransform(script, transformOwner, transform);
                        break;
                    case BaseCommand command:
                        _commandEditService.RemoveCommand(script, command);
                        break;
                    case ScriptParameterInfo parameter:
                        _commandEditService.RemoveParameter(script, parameter);
                        break;
                    case ScriptExpressionInfo expression:
                        _commandEditService.RemoveExpression(script, expression);
                        break;
                    case ScriptPlacementPoint point:
                        script.PlacementPoints?.Remove(point);
                        break;
                }
            }

            ScriptModelContextService.Normalize(script);
            _session.RefreshValues();
            BindPropertyObject(null);
            BuildCommandTree();
            MarkDirty();
            StatusText.Text = targets.Count == 1
                ? T("Status_Deleted", deletedName)
                : T("Status_BatchDeleted", targets.Count);
        }

        private static bool IsDeletableModelNode(TreeViewItem item) => item?.Tag is BaseCommand
            || item?.Tag is BaseTransformCommand
            || item?.Tag is ScriptParameterInfo
            || item?.Tag is ScriptExpressionInfo
            || item?.Tag is ScriptPlacementPoint;

        private void CopyCommandOrTransform()
        {
            TreeViewItem selectedNode = TvCommands.SelectedItem as TreeViewItem;
            object copied = selectedNode == null ? null : selectedNode.Tag;
            _scriptClipboardService.Set(copied);
            StatusText.Text = copied == null ? T("Status_NoNodeToCopy") : T("Status_NodeCopied");
        }

        private void PasteCommandOrTransform()
        {
            if (!_scriptClipboardService.HasValue)
            {
                StatusText.Text = T("Status_ClipboardEmpty");
                return;
            }

            ScriptInfo si = GetSelectedScript();
            if (si == null)
                return;

            ScriptModelContextService.Normalize(si);
            EnsureCommandTreeRootNodes();

            if (_scriptClipboardService.Is<BaseTransformCommand>())
            {
                PasteTransformCommand(si);
                return;
            }

            if (_scriptClipboardService.Is<BaseCommand>())
            {
                PasteBaseCommand(si);
                return;
            }

            if (_scriptClipboardService.Is<ScriptParameterInfo>())
            {
                PasteScriptParameter(si);
                return;
            }
            if (_scriptClipboardService.Is<ScriptExpressionInfo>())
                PasteScriptExpression(si);
        }

        private void PasteTransformCommand(ScriptInfo script)
        {
            BaseTransformCommand newTransform = _scriptClipboardService.Clone<BaseTransformCommand>();
            if (newTransform == null)
                return;

            TreeViewItem selectedNode = TvCommands.SelectedItem as TreeViewItem;
            TreeViewItem commandNode = selectedNode?.Tag is BaseCommand ? selectedNode
                : selectedNode?.Tag is BaseTransformCommand ? selectedNode.Parent as TreeViewItem : null;
            BaseCommand owner = commandNode?.Tag as BaseCommand;
            if (owner == null)
            {
                StatusText.Text = T("Status_SelectCommandForTransform");
                return;
            }
            newTransform.Name = _scriptNameService.GenerateTransformName(script, newTransform);
            newTransform.ScriptId = script.Id;
            _commandEditService.AddTransform(script, owner, newTransform);
            TreeViewItem node = _commandTreeNodeFactory.CreateTransformNode(newTransform);
            commandNode.Items.Add(node);
            commandNode.IsExpanded = true;
            node.IsSelected = true;
            StatusText.Text = T("Status_TransformPasted", newTransform.Name);
            MarkDirty();
        }

        private void PasteBaseCommand(ScriptInfo script)
        {
            BaseCommand newCommand = _scriptClipboardService.Clone<BaseCommand>();
            if (newCommand == null)
                return;

            HashSet<string> availableIds = new HashSet<string>(
                (script.InputCommands ?? new List<BaseCommand>())
                    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Id))
                    .Select(x => x.Id),
                System.StringComparer.OrdinalIgnoreCase);
            List<string> missingIds = ScriptCommandReferenceService.GetReferencedCommandIds(newCommand)
                .Where(id => !availableIds.Contains(id))
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (missingIds.Count > 0)
            {
                string ownerName = string.IsNullOrWhiteSpace(newCommand.Name) ? newCommand.GetType().Name : newCommand.Name;
                string message = string.Join(System.Environment.NewLine,
                    missingIds.Select(id => T("Validation_ReferenceNotFound", ownerName, id)));
                StatusText.Text = message;
                LogWarning(message);
                return;
            }

            newCommand.Id = System.Guid.NewGuid().ToString("N");
            newCommand.Name = GetDefaultNameForCommand(newCommand);
            newCommand.ScriptId = script.Id;
            _commandEditService.AddCommand(script, newCommand);

            var node = _commandTreeNodeFactory.CreateCommandNode(newCommand);
            _shapeNode.Items.Add(node);
            _shapeNode.IsExpanded = true;
            node.IsSelected = true;
            StatusText.Text = T("Status_CommandPasted", newCommand.Name);
            MarkDirty();
        }

        private void PasteScriptParameter(ScriptInfo script)
        {
            ScriptParameterInfo newParameter = _scriptClipboardService.Clone<ScriptParameterInfo>();
            if (newParameter == null)
                return;

            IEnumerable<string> names = (script.ScriptParameterInfos ?? new List<ScriptParameterInfo>()).Select(x => x.Name)
                .Concat((script.ScriptExpressions ?? new List<ScriptExpressionInfo>()).Select(x => x.Name));
            newParameter.Name = _scriptNameService.GenerateUniqueName(newParameter.Name, names);
            _commandEditService.AddParameter(script, newParameter);

            var node = _commandTreeNodeFactory.CreateParameterNode(newParameter);
            _paramNode.Items.Add(node);
            _paramNode.IsExpanded = true;
            node.IsSelected = true;
            _session.RefreshValues();
            StatusText.Text = T("Status_ParameterPasted", newParameter.Name);
            MarkDirty();
        }

        private void PasteScriptExpression(ScriptInfo script)
        {
            ScriptExpressionInfo expression = _scriptClipboardService.Clone<ScriptExpressionInfo>();
            if (expression == null)
                return;

            IEnumerable<string> names = (script.ScriptParameterInfos ?? new List<ScriptParameterInfo>()).Select(x => x.Name)
                .Concat((script.ScriptExpressions ?? new List<ScriptExpressionInfo>()).Select(x => x.Name));
            expression.Name = _scriptNameService.GenerateUniqueName(expression.Name, names);
            _commandEditService.AddExpression(script, expression);
            TreeViewItem node = CommandTreeNodeFactory.CreateExpressionNode(expression);
            _expressionNode.Items.Add(node);
            _expressionNode.IsExpanded = true;
            node.IsSelected = true;
            _session.RefreshValues();
            StatusText.Text = T("Status_ExpressionPasted", expression.Name);
            MarkDirty();
        }

        private static string GetRawNodeName(TreeViewItem selectedNode)
        {
            if (selectedNode == null || selectedNode.Tag == null)
                return string.Empty;

            if (selectedNode.Tag is BaseCommand cmd)
                return cmd.Name;
            if (selectedNode.Tag is BaseTransformCommand transform)
                return transform.Name;
            if (selectedNode.Tag is ScriptParameterInfo parameter)
                return parameter.Name;
            if (selectedNode.Tag is ScriptExpressionInfo expression)
                return expression.Name;
            if (selectedNode.Tag is ScriptPlacementPoint point)
                return point.Name;

            return selectedNode.Header == null ? string.Empty : selectedNode.Header.ToString();
        }

        private void EnsureCommandTreeRootNodes()
        {
            if (_paramNode != null && _expressionNode != null && _shapeNode != null)
                return;

            BuildCommandTree();
        }
    }
}
