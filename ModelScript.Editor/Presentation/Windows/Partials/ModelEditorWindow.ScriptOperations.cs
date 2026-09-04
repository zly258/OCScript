using ModelScript.Application.Services;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Models.Results;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private void ImportScript()
        {
            if (!ConfirmSaveIfDirty())
                return;

            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = T("Dialog_ImportScript"),
                Filter = T("Filter_ModelScriptAllFiles"),
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog(this) != true)
                return;

            ScriptInfo script = ScriptHelper.ReadFromJson(dialog.FileName, out string error);
            if (script == null)
            {
                AppendLog("ERROR", T("Log_ImportScriptFailed", error));
                return;
            }

            ScriptModelContextService.Normalize(script);
            ScriptValidationResult validation = ScriptValidator.ValidateForSave(script);
            if (!validation.Success)
            {
                StatusText.Text = T("Status_ImportValidationFailed");
                AppendLog("ERROR", T("Log_ImportValidationFailed", validation.GetMessage()));
                return;
            }

            string localPath = Path.Combine(ScriptStoragePaths.GetScriptLibraryPath(), script.Id + ScriptStoragePaths.ScriptExtension);
            if (File.Exists(localPath))
            {
                script.Id = Guid.NewGuid().ToString("N");
                ScriptModelContextService.Normalize(script);
            }

            try
            {
                ScriptHelper.SaveToJson(script);
                _scriptTreeEditService.AddOrSelectScript(TvScripts, script);
                StatusText.Text = T("Status_ScriptImported", script.Name);
                AppendLog("OK", StatusText.Text);
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_ImportScriptFailed", ex.Message));
            }
        }

        private void ExportScript()
        {
            ScriptInfo script = GetSelectedScript();
            if (script == null)
            {
                LogInfo(T("Log_SelectScriptToExport"));
                return;
            }
            CommitPropertyGridEdit();
            ScriptValidationResult validation = ScriptValidator.ValidateForSave(script);
            if (!validation.Success)
            {
                StatusText.Text = T("Status_ExportValidationFailed");
                AppendLog("ERROR", T("Log_ExportValidationFailed", validation.GetMessage()));
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = T("Dialog_ExportScript"),
                Filter = T("Filter_ModelScriptJson"),
                FileName = SanitizeFileName(script.Name) + ScriptStoragePaths.ScriptExtension,
                AddExtension = true,
                DefaultExt = ScriptStoragePaths.ScriptExtension
            };
            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                string json = ScriptJsonSerializer.Serialize(script);
                File.WriteAllText(dialog.FileName, json, new UTF8Encoding(true));
                StatusText.Text = T("Status_ScriptExported", dialog.FileName);
                AppendLog("OK", StatusText.Text);
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_ExportFailed", ex.Message));
            }
        }

        private static string SanitizeFileName(string name)
        {
            string value = string.IsNullOrWhiteSpace(name) ? "ModelScript" : name.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                value = value.Replace(c, '_');
            return value;
        }

        private void CreateNewScript()
        {
            if (!ConfirmSaveIfDirty())
                return;

            string defaultName = GenerateNewScriptName();
            string input = Prompt(T("Dialog_NewScript"), T("Prompt_ScriptName"), defaultName);
            if (string.IsNullOrWhiteSpace(input))
                return;

            TreeViewItem selectedNode = TvScripts.SelectedItem as TreeViewItem;
            TreeViewItem node;
            try
            {
                node = _scriptTreeEditService.CreateScript(TvScripts, selectedNode, input);
            }
            catch (Exception ex)
            {
                StatusText.Text = T("Status_NewScriptFailed");
                AppendLog("ERROR", T("Log_NewScriptFailed", ex.Message));
                return;
            }

            if (node == null)
            {
                StatusText.Text = T("Status_NewScriptFailed");
                return;
            }

            node.IsSelected = true;
            GetViewportController()?.ClearScene();
            StatusText.Text = T("Status_NewScriptCreated", input.Trim());
            ClearDirty();
        }

        private string GenerateNewScriptName()
        {
            return _scriptTreeEditService.GenerateNewScriptName(TvScripts, _scriptNameService);
        }

        private void CreateNewGroup()
        {
            string input = Prompt(T("Dialog_NewGroup"), T("Prompt_GroupName"));
            if (string.IsNullOrWhiteSpace(input))
                return;
            if (input.Contains(','))
            {
                StatusText.Text = T("Validation_GroupNameInvalid");
                return;
            }

            TreeViewItem node = _scriptTreeEditService.CreateGroup(TvScripts, input);
            if (node != null)
            {
                node.IsExpanded = true;
                node.IsSelected = true;
                StatusText.Text = T("Status_NewGroupCreated", input.Trim());
            }
        }

        private void RenameScriptOrGroup()
        {
            TreeViewItem selectedNode = TvScripts.SelectedItem as TreeViewItem;
            if (!CanRenameScriptNode(selectedNode))
            {
                StatusText.Text = T("Status_SelectScriptOrGroupToRename");
                return;
            }

            ScriptInfo script = selectedNode.Tag as ScriptInfo;
            string title = script == null ? T("Dialog_RenameGroup") : T("Dialog_RenameScript");
            string message = T("Prompt_NewName");
            string oldName = selectedNode.Header == null ? string.Empty : selectedNode.Header.ToString();
            string input = Prompt(title, message, oldName);
            if (string.IsNullOrWhiteSpace(input))
                return;
            if (script == null && input.Contains(','))
            {
                StatusText.Text = T("Validation_GroupNameInvalid");
                return;
            }

            if (_scriptTreeEditService.RenameNode(TvScripts, selectedNode, input, message =>
            {
                StatusText.Text = message;
                AppendLog("ERROR", message);
            }))
            {
                StatusText.Text = T("Status_Renamed", input.Trim());
                if (script != null)
                    MarkDirty();
            }
        }

        private static bool CanRenameScriptNode(TreeViewItem selectedNode)
        {
            if (selectedNode == null)
                return false;

            return !string.Equals(selectedNode.Tag as string, "ScriptsRoot", StringComparison.Ordinal);
        }

        private void DeleteScriptOrGroup()
        {
            IReadOnlyList<TreeViewItem> checkedItems = TreeNodeHeaderService.GetCheckedItems(TvScripts);
            List<TreeViewItem> targets = (checkedItems.Count > 0
                    ? checkedItems
                    : new[] { TvScripts.SelectedItem as TreeViewItem }.Where(x => x != null).ToList())
                .Where(x => x != null && !string.Equals(x.Tag as string, "ScriptsRoot", StringComparison.Ordinal))
                .ToList();

            if (targets.Count == 0)
            {
                StatusText.Text = T("Status_SelectScriptOrGroupToDelete");
                return;
            }

            IReadOnlyList<TreeViewItem> topLevelTargets = TreeNodeHeaderService.RemoveDescendantsOfSelected(targets);
            string deletedName = topLevelTargets.Count == 1 ? TreeNodeHeaderService.GetText(topLevelTargets[0]) : string.Empty;
            string deletePrompt = topLevelTargets.Count == 1
                ? T("Prompt_DeleteSingle", deletedName)
                : T("Prompt_DeleteMultiple", topLevelTargets.Count);
            if (MessageBox.Show(this, deletePrompt, T("Prompt_DeleteTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                StatusText.Text = T("Status_DeleteCancelledOrFailed");
                return;
            }

            string deleteError = null;
            bool deleted = _scriptTreeEditService.DeleteNodes(topLevelTargets, message =>
            {
                deleteError = message;
                AppendLog("ERROR", message);
            });

            if (!deleted)
            {
                StatusText.Text = string.IsNullOrWhiteSpace(deleteError) ? T("Status_DeleteCancelledOrFailed") : deleteError;
                return;
            }

            BindPropertyObject(null);
            BuildCommandTree();
            StatusText.Text = topLevelTargets.Count == 1
                ? T("Status_Deleted", deletedName)
                : T("Status_BatchDeleted", topLevelTargets.Count);
        }

        private void CopyScriptOrGroup()
        {
            TreeViewItem selectedNode = TvScripts.SelectedItem as TreeViewItem;
            ScriptTreeEditService.CopyNode(selectedNode, _scriptClipboardService);
            StatusText.Text = selectedNode == null ? T("Status_NoScriptOrGroupToCopy") : T("Status_ScriptTreeNodeCopied");
        }

        private void PasteScriptOrGroup()
        {
            TreeViewItem selectedNode = TvScripts.SelectedItem as TreeViewItem;
            string pasteError = null;
            bool pasted = _scriptTreeEditService.PasteNode(
                TvScripts,
                selectedNode,
                _scriptClipboardService,
                _scriptNameService,
                message =>
                {
                    pasteError = message;
                    AppendLog("ERROR", message);
                });
            StatusText.Text = pasted
                ? T("Status_ScriptTreeNodePasted")
                : string.IsNullOrWhiteSpace(pasteError) ? T("Status_PasteUnsupported") : pasteError;
        }
    }
}
