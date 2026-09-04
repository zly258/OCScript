using ModelScript.Scripting.Transforms;
using ModelScript.Localization;
using ModelScript.Models.Results;
using ModelScript.Presentation.Dialogs;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Commands;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private string Prompt(string title, string message, string defaultText = "")
        {
            return PromptDialog.Show(this, title, message, defaultText);
        }

        private void TbScriptSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (BtnClearScriptSearch != null)
                BtnClearScriptSearch.Visibility = string.IsNullOrEmpty(TbScriptSearch.Text) ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;

            if (_scriptSearchTimer == null)
            {
                ApplyScriptSearchFilter();
                return;
            }

            _scriptSearchTimer.Stop();
            _scriptSearchTimer.Start();
        }

        private void ApplyScriptSearchFilter()
        {
            TreeSearchResult result = _treeSearchService.ApplyScriptFilter(TvScripts, TbScriptSearch.Text);
            string keyword = TbScriptSearch.Text == null ? string.Empty : TbScriptSearch.Text.Trim();

            if (string.IsNullOrWhiteSpace(keyword))
            {
                StatusText.Text = LanguageManager.Instance.GetString("Status_SearchCleared");
                return;
            }

            if (result.MatchCount == 0)
                StatusText.Text = LanguageManager.Instance.GetString("Status_SearchNotFound", keyword);
            else
                StatusText.Text = LanguageManager.Instance.GetString("Status_SearchMatches", keyword, result.MatchCount);
        }

        private void SwitchLanguage(string cultureName)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(cultureName);
            LanguageManager.Instance.SwitchLanguageAndRefresh(culture);
            StatusText.Text = LanguageManager.Instance.GetString("Status_LanguageChanged");
        }

        private void UpdateUIStrings()
        {
            _windowBaseTitle = LanguageManager.Instance.GetString("Window_Title_ScriptEditor");
            RefreshScriptRootLocalizedHeader();
            RefreshScriptTreeLocalizedHeaders(TvScripts.Items);
            UpdateSearchClearButtonState();
            RefreshCommandTreeLocalizedHeaders(TvCommands.Items);
            if (_propertyGrid != null && _currentPropertyObject != null)
            {
                TypeDescriptor.Refresh(_currentPropertyObject);
                _propertyGrid.Refresh();
            }
            UpdateViewportStatus();
            ApplyWindowTitle();
        }

        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        private void RefreshScriptRootLocalizedHeader()
        {
            if (TvScripts.Items.Count > 0 && TvScripts.Items[0] is TreeViewItem root)
                TreeNodeHeaderService.SetSingleColumnHeader(root, LanguageManager.Instance.GetString("Scripts"), false);
        }

        private static void RefreshScriptTreeLocalizedHeaders(ItemCollection items)
        {
            if (items == null)
                return;

            foreach (object item in items)
            {
                if (item is not TreeViewItem treeItem)
                    continue;

                TreeNodeHeaderService.SetSingleColumnHeader(treeItem, TreeNodeHeaderService.GetText(treeItem),
                    treeItem.Header is not TreeNodeHeader header || header.IsCheckable);

                RefreshScriptTreeLocalizedHeaders(treeItem.Items);
            }
        }

        private void RefreshCommandTreeLocalizedHeaders(ItemCollection items)
        {
            if (_infoNode != null)
            {
                TreeNodeHeaderService.SetHeader(_infoNode, LanguageManager.Instance.GetString("Node_Info"), false);
                if (_infoNode.Header is TreeNodeHeader header)
                    header.TypeText = LanguageManager.Instance.GetString("Node_Info");
            }

            if (_paramNode != null)
            {
                TreeNodeHeaderService.SetHeader(_paramNode, LanguageManager.Instance.GetString("Node_Parameters"), false);
                if (_paramNode.Header is TreeNodeHeader header)
                    header.TypeText = LanguageManager.Instance.GetString("Node_Parameters");
            }
            if (_expressionNode != null)
            {
                TreeNodeHeaderService.SetHeader(_expressionNode, LanguageManager.Instance.GetString("Node_Expressions"), false);
                if (_expressionNode.Header is TreeNodeHeader header)
                    header.TypeText = LanguageManager.Instance.GetString("Node_Expressions");
            }

            if (_shapeNode != null)
            {
                TreeNodeHeaderService.SetHeader(_shapeNode, LanguageManager.Instance.GetString("Node_Shapes"), false);
                if (_shapeNode.Header is TreeNodeHeader header)
                    header.TypeText = LanguageManager.Instance.GetString("Node_Shapes");
            }

            if (items == null)
                return;

            foreach (object item in items)
            {
                TreeViewItem treeItem = item as TreeViewItem;
                if (treeItem == null)
                    continue;

                // SetHeader always recomputes TypeText, so every node updates its type column after
                // the language dictionary changes even when the user-defined name stays unchanged.
                TreeNodeHeaderService.SetHeader(treeItem, TreeNodeHeaderService.GetText(treeItem),
                    treeItem.Header is not TreeNodeHeader header || header.IsCheckable);

                if (treeItem.Tag is ScriptParameterInfo parameter)
                    TreeNodeHeaderService.SetHeader(treeItem, _scriptNameService.GetParameterDisplayName(parameter));
                else if (treeItem.Tag is ScriptExpressionInfo expression)
                    TreeNodeHeaderService.SetHeader(treeItem, expression.Name);
                else if (treeItem.Tag is ScriptPlacementPoint point)
                    TreeNodeHeaderService.SetHeader(treeItem, point.Name);
                else if (treeItem.Tag is BaseCommand command)
                    TreeNodeHeaderService.SetHeader(treeItem, _scriptNameService.GetCommandDisplayName(command));
                else if (treeItem.Tag is BaseTransformCommand transform)
                    TreeNodeHeaderService.SetHeader(treeItem, _scriptNameService.GetTransformTreeDisplayName(transform));

                RefreshCommandTreeLocalizedHeaders(treeItem.Items);
            }
        }
    }
}
