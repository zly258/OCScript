using ModelScript.Presentation.Tree.Builders;
using ModelScript.Presentation.PropertyGrid;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Models.Results;
using ModelScript.Application.Services;
using ModelScript.Application.Runtime;
using ModelScript.Presentation.Interaction;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Transforms;
using ModelScript.Localization;
using ModelScript;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Globalization;
using System.ComponentModel;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow : Window, IDisposable
    {
        private readonly IScriptExecutionRuntime _runtime;
        private readonly ScriptEditorSession _session;
        private readonly CommandTreeNodeFactory _commandTreeNodeFactory = new CommandTreeNodeFactory();
        private readonly CommandTreeBuilder _commandTreeBuilder;
        private readonly ScriptCommandEditService _commandEditService = new ScriptCommandEditService();
        private readonly TreeSearchService _treeSearchService = new TreeSearchService();
        private readonly TreeDragDropService _treeDragDropService = new TreeDragDropService();
        private readonly ScriptNameService _scriptNameService = new ScriptNameService();
        private readonly ScriptClipboardService _scriptClipboardService = new ScriptClipboardService();
        private readonly ScriptTreeEditService _scriptTreeEditService = new ScriptTreeEditService();
        private readonly CommandTreeDragDropService _commandTreeDragDropService = new CommandTreeDragDropService();

        private System.Windows.Forms.PropertyGrid _propertyGrid;
        private object _currentPropertyObject;

        private TreeViewItem _infoNode;
        private TreeViewItem _paramNode;
        private TreeViewItem _expressionNode;
        private TreeViewItem _shapeNode;
        private DispatcherTimer _scriptSearchTimer;
        private readonly DispatcherTimer _liveRefreshTimer;
        private bool _liveRefreshRunning;
        private bool _isDirty;
        private string _windowBaseTitle = string.Empty;
        private ViewportStandardView _currentViewportView = ViewportStandardView.Isometric;

        public ModelEditorWindow(IScriptExecutionRuntime runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            InitializeComponent();
            ApplyInitialWindowSize();
            _commandTreeBuilder = new CommandTreeBuilder(_commandTreeNodeFactory);
            _session = new ScriptEditorSession(_runtime);
            _liveRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            _liveRefreshTimer.Tick += (sender, args) =>
            {
                _liveRefreshTimer.Stop();
                RunSelectedScriptLive();
            };

            InitializeWindowEventHandlers();
            InitializeScriptContextMenuHandlers();
            InitializeCommandContextMenuHandlers();
            InitializeCommandDragDropHandlers();
            InitializeScriptSearch();

            LoadingBar.Visibility = Visibility.Collapsed;
            Closing += ModelEditorWindow_Closing;
            Loaded += ModelEditorWindow_Loaded;
            Closed += ModelEditorWindow_Closed;
        }

        private void ApplyInitialWindowSize()
        {
            Rect workArea = SystemParameters.WorkArea;
            const double screenMargin = 48;

            Width = Math.Min(Width, Math.Max(MinWidth, workArea.Width - screenMargin));
            Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - screenMargin));
        }

        private void ModelEditorWindow_Closed(object sender, EventArgs e)
        {
            _liveRefreshTimer.Stop();
            _scriptSearchTimer?.Stop();
            LanguageManager.Instance.LanguageChanged -= LanguageManager_LanguageChanged;
        }

        private void LanguageManager_LanguageChanged(object sender, EventArgs e)
        {
            UpdateUIStrings();
        }

        private void TvScripts_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            BuildCommandTree();
        }

        private void TvCommands_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var cmdItem = TvCommands.SelectedItem as TreeViewItem;
            if (!ShouldShowPropertiesForCommandNode(cmdItem))
            {
                BindPropertyObject(null);
                return;
            }

            ScriptInfo si = GetSelectedScript();
            if (cmdItem.Tag is BaseCommand cmd)
            {
                if (si != null)
                {
                    cmd.InputCommands = si.InputCommands;
                    cmd.ScriptId = si.Id;
                }
            }
            else if (cmdItem.Tag is BaseTransformCommand tCmd)
            {
                if (si != null)
                    tCmd.ScriptId = si.Id;
            }

            BindPropertyObject(cmdItem.Tag);
        }

        private void TvScripts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            TreeViewItem clickedItem = _treeDragDropService.FindTreeViewItem(e.OriginalSource as DependencyObject);
            if (!CanRenameScriptNode(clickedItem))
                return;

            clickedItem.IsSelected = true;
            RenameScriptOrGroup();
            e.Handled = true;
        }

        private void TvCommands_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            TreeViewItem clickedItem = _treeDragDropService.FindTreeViewItem(e.OriginalSource as DependencyObject);
            if (!CanRenameCommandNode(clickedItem))
                return;

            clickedItem.IsSelected = true;
            RenameCommand();
            e.Handled = true;
        }

        private void LoadScripts()
        {
            if (!ConfirmSaveIfDirty())
                return;

            SetBusy(true, T("Status_LoadingLibrary"));
            try
            {
                BindPropertyObject(null);

                ScriptLoadResult loadResult = _session.LoadAll();
                ScriptTreeBuilder.Build(TvScripts, loadResult.Scripts);

                if (loadResult.Errors.Count > 0)
                {
                    StatusText.Text = T("Status_LoadCompleteWithErrors", loadResult.Scripts.Count, loadResult.Errors.Count);
                    string detail = string.Join(Environment.NewLine, loadResult.Errors.Take(6).Select(x => string.Format(CultureInfo.CurrentCulture, "{0}: {1}", Path.GetFileName(x.FilePath), x.Message)));
                    LogWarning(T("Log_LoadPartialFailure", loadResult.Errors.Count, detail));
                }
                else
                {
                    StatusText.Text = T("Status_LoadComplete", loadResult.Scripts.Count);
                }

                ClearDirty();
            }
            catch (Exception ex)
            {
                StatusText.Text = T("Status_LoadFailed");
                AppendLog("ERROR", T("Log_LoadFailed", ex.Message));
            }
            finally
            {
                SetBusy(false, StatusText.Text);
            }
        }

        private void BuildCommandTree()
        {
            ScriptInfo scriptInfo = GetSelectedScript();
            if (scriptInfo == null)
            {
                TvCommands.Items.Clear();
                BindPropertyObject(null);
                GetViewportController()?.ClearScene();
                return;
            }

            ScriptModelContextService.Normalize(scriptInfo);
            _session.Attach(scriptInfo);
            _commandTreeBuilder.Build(TvCommands, scriptInfo, GetDefaultNameForCommand, GetDefaultNameForTransform, out _infoNode, out _paramNode, out _expressionNode, out _shapeNode);
            BindPropertyObject(scriptInfo);
        }

        private static bool ShouldShowPropertiesForCommandNode(TreeViewItem cmdItem)
        {
            if (cmdItem == null || cmdItem.Tag == null)
                return false;

            string rootKey = cmdItem.Tag as string;
            if (!string.IsNullOrWhiteSpace(rootKey))
                return rootKey != "ParametersRoot" && rootKey != "ExpressionsRoot";

            if (cmdItem.Tag is BaseCommand)
                return true;

            return cmdItem.Tag is BaseTransformCommand
                || cmdItem.Tag is ScriptInfo
                || cmdItem.Tag is ScriptParameterInfo
                || cmdItem.Tag is ScriptExpressionInfo
                || cmdItem.Tag is ScriptPlacementPoint
                || cmdItem.Tag.GetType().Name == "ScriptShapeRootInfo";
        }

        private string GetDefaultNameForCommand(BaseCommand cmd)
        {
            return _scriptNameService.GenerateCommandName(GetSelectedScript(), cmd);
        }

        private string GetDefaultNameForTransform(BaseTransformCommand transform)
        {
            return _scriptNameService.GenerateTransformName(GetSelectedScript(), transform);
        }

        private bool ConfirmSaveIfDirty()
        {
            if (!_isDirty)
                return true;

            ScriptInfo script = GetSelectedScript();
            MessageBoxResult result = MessageBox.Show(
                this,
                T("Prompt_UnsavedChanges"),
                T("Prompt_SaveConfirmation"),
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Cancel)
                return false;

            if (result == MessageBoxResult.Yes)
            {
                return TrySaveSelectedScript(true);
            }

            // User clicked No: discard unsaved changes and continue
            ClearDirty();
            if (script != null)
                _session.History.Reset(script);
            return true;
        }

        private void SaveSelectedScript()
        {
            TrySaveSelectedScript(true);
        }

        private bool TrySaveSelectedScript(bool showMessage)
        {
            try
            {
                var scriptInfo = GetSelectedScript();
                if (scriptInfo == null)
                {
                    StatusText.Text = T("Status_SelectScript");
                    if (showMessage)
                        LogInfo(T("Log_SelectScriptToSave"));
                    return false;
                }

                CommitPropertyGridEdit();
                ScriptValidationResult result = _session.Save(scriptInfo);
                if (!result.Success)
                {
                    StatusText.Text = T("Status_SaveValidationFailed");
                    if (showMessage)
                        LogWarning(result.GetMessage());
                    return false;
                }

                _session.History.MarkSaved(scriptInfo);
                ClearDirty();
                StatusText.Text = T("Status_ScriptSaved", scriptInfo.Name);
                if (showMessage)
                    LogSuccess(StatusText.Text);
                return true;
            }
            catch (Exception ex)
            {
                StatusText.Text = T("Status_SaveFailed");
                if (showMessage)
                    AppendLog("ERROR", T("Log_SaveFailed", ex.Message));
                return false;
            }
        }

        private void RunSelectedScript()
        {
            try
            {
                var scriptInfo = GetSelectedScript();
                if (scriptInfo == null)
                {
                    GetViewportController()?.ClearScene();
                    StatusText.Text = T("Status_SelectScript");
                    LogInfo(T("Log_SelectScript"));
                    return;
                }

                SetBusy(true, T("Status_RunningScript", scriptInfo.Name));
                CommitPropertyGridEdit();
                ScriptRunResult runResult = _session.Run(scriptInfo);
                StatusText.Text = runResult.Message;
                if (!runResult.Success)
                {
                    GetViewportController()?.ClearScene();
                    LogWarning(runResult.Message);
                }
                else
                {
                    FitViewport();
                }
            }
            catch (Exception ex)
            {
                GetViewportController()?.ClearScene();
                StatusText.Text = T("Status_RunException");
                AppendLog("ERROR", T("Log_RunFailed", ex.Message));
            }
            finally
            {
                SetBusy(false, StatusText.Text);
            }
        }

        private ScriptInfo GetSelectedScript()
        {
            var item = TvScripts.SelectedItem as TreeViewItem;
            if (item?.Tag is ScriptInfo si)
                return si;
            return null;
        }

        private void BindPropertyObject(object value)
        {
            if (_propertyGrid == null)
            {
                _currentPropertyObject = value;
                return;
            }

            if (ReferenceEquals(_currentPropertyObject, value))
            {
                _propertyGrid.Refresh();
                return;
            }

            _currentPropertyObject = value;
            PropertyGridTypeDescriptionProvider.Prepare(value, GetSelectedScript());
            _propertyGrid.SelectedObject = value;
        }

        private void CommitPropertyGridEdit()
        {
            _propertyGrid?.Validate();
            _liveRefreshTimer.Stop();
        }

        private void RefreshSelectedTreeHeader()
        {
            var item = TvCommands.SelectedItem as TreeViewItem;
            if (item == null || item.Tag == null)
                return;

            if (item.Tag is BaseCommand cmd)
                TreeNodeHeaderService.SetHeader(item, _scriptNameService.GetCommandDisplayName(cmd));
            else if (item.Tag is BaseTransformCommand transform)
                TreeNodeHeaderService.SetHeader(item, GetTreeHeaderForTransform(transform));
            else if (item.Tag is ScriptParameterInfo parameter)
                TreeNodeHeaderService.SetHeader(item, _scriptNameService.GetParameterDisplayName(parameter));
            else if (item.Tag is ScriptExpressionInfo expression)
                TreeNodeHeaderService.SetHeader(item, expression.Name);
            else if (item.Tag is ScriptPlacementPoint point)
                TreeNodeHeaderService.SetHeader(item, point.Name);
        }

        private string GetTreeHeaderForTransform(BaseTransformCommand transform)
        {
            if (transform == null)
                return string.Empty;

            return _scriptNameService.GetTransformTreeDisplayName(transform);
        }

        private void MarkDirty(bool triggerLiveRefresh = true)
        {
            if (triggerLiveRefresh)
                QueueLiveRefresh();
            if (_isDirty)
                return;

            _isDirty = true;
            ApplyWindowTitle();
        }

        private void QueueLiveRefresh()
        {
            if (BtnLiveRefresh?.IsChecked != true || _liveRefreshRunning || GetSelectedScript() == null)
                return;

            _liveRefreshTimer.Stop();
            _liveRefreshTimer.Start();
        }

        private void RunSelectedScriptLive()
        {
            if (BtnLiveRefresh?.IsChecked != true || _liveRefreshRunning)
                return;

            ScriptInfo scriptInfo = GetSelectedScript();
            if (scriptInfo == null)
            {
                GetViewportController()?.ClearScene();
                return;
            }

            try
            {
                _liveRefreshRunning = true;
                CommitPropertyGridEdit();
                ScriptRunResult result = _session.Run(scriptInfo);
                if (!result.Success)
                {
                    GetViewportController()?.ClearScene();
                    StatusText.Text = result.Message;
                }
            }
            catch (Exception ex)
            {
                GetViewportController()?.ClearScene();
                StatusText.Text = T("Status_LiveRefreshFailed", ex.Message);
            }
            finally
            {
                _liveRefreshRunning = false;
            }
        }

        private void OpenSelectedScript()
        {
            ScriptInfo script = GetSelectedScript();
            if (script == null)
            {
                LogInfo(T("Status_SelectScriptLeft"));
                return;
            }

            BuildCommandTree();
            StatusText.Text = T("Status_OpenedScriptPrefix") + script.Name;
        }

        private void OpenSamplesMenu()
        {
            if (BtnSamples?.ContextMenu == null)
                return;
            BtnSamples.ContextMenu.PlacementTarget = BtnSamples;
            BtnSamples.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            BtnSamples.ContextMenu.IsOpen = true;
        }

        private void ClearDirty()
        {
            _isDirty = false;
            ApplyWindowTitle();
        }

        private void ApplyWindowTitle()
        {
            Title = _isDirty ? _windowBaseTitle + " *" : _windowBaseTitle;
        }

        private void SetBusy(bool busy, string message)
        {
            StatusText.Text = message;
            LoadingBar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            LoadingBar.IsIndeterminate = busy;
            BtnSave.IsEnabled = !busy;
            BtnRun.IsEnabled = !busy;
            BtnReload.IsEnabled = !busy;
            MainRibbon.IsEnabled = !busy;
        }

        private void AppendLog(string level, string message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => AppendLog(level, message)));
                return;
            }
            string line = $"{DateTime.Now:HH:mm:ss}  [{level}]  {message}";
            LogList.Items.Add(line);
            while (LogList.Items.Count > 500)
                LogList.Items.RemoveAt(0);
            if (LogList.Items.Count > 0)
                LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
        }

        private void CopySelectedLog()
        {
            if (LogList.SelectedItems.Count == 0)
                return;
            string text = string.Join(Environment.NewLine, LogList.SelectedItems.Cast<object>().Select(x => x?.ToString() ?? string.Empty));
            Clipboard.SetText(text);
        }

        private void CopyAllLog()
        {
            if (LogList.Items.Count == 0)
                return;
            string text = string.Join(Environment.NewLine, LogList.Items.Cast<object>().Select(x => x?.ToString() ?? string.Empty));
            Clipboard.SetText(text);
        }

        private void LogList_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.C && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                CopySelectedLog();
                e.Handled = true;
            }
        }

        private void LogInfo(string message) => AppendLog("INFO", message);
        private void LogSuccess(string message) => AppendLog("OK", message);
        private void LogWarning(string message) => AppendLog("WARN", message);

        private IViewportController GetViewportController() => _runtime as IViewportController;

        private void SetViewportVisualStyle(ViewportVisualStyle style)
        {
            var controller = GetViewportController();
            if (controller == null)
            {
                AppendLog("WARN", T("Log_VisualStyleUnsupported"));
                return;
            }
            controller.SetVisualStyle(style);
            UpdateViewportStatus();
            AppendLog("VIEW", T("Log_VisualStyleChanged", GetVisualStyleText(style)));
        }

        private void SetViewportView(ViewportStandardView view)
        {
            var controller = GetViewportController();
            if (controller == null)
            {
                AppendLog("WARN", T("Log_StandardViewUnsupported"));
                return;
            }
            controller.SetStandardView(view);
            _currentViewportView = view;
            UpdateViewportStatus();
        }

        private void FitViewport() => GetViewportController()?.FitAll();

        private void RefreshViewport()
        {
            IViewportController controller = GetViewportController();
            if (controller == null)
            {
                AppendLog("WARN", T("Log_StandardViewUnsupported"));
                return;
            }

            if (GetSelectedScript() == null)
            {
                controller.ClearScene();
                StatusText.Text = T("Status_SelectScript");
                return;
            }

            RunSelectedScript();
            controller.Refresh();
            AppendLog("VIEW", T("Log_ViewRefreshed"));
        }

        private void UpdateViewportStatus()
        {
            if (ViewportStatusText == null)
                return;
            ViewportVisualStyle style = GetViewportController()?.VisualStyle ?? ViewportVisualStyle.ShadedWithEdges;
            ViewportStatusText.Text = GetVisualStyleText(style) + " | " + GetViewText(_currentViewportView);
        }

        private static string GetVisualStyleText(ViewportVisualStyle style) => style switch
        {
            ViewportVisualStyle.Transparent => LanguageManager.Instance.GetString("View_Transparent"),
            ViewportVisualStyle.Wireframe => LanguageManager.Instance.GetString("View_Wireframe"),
            _ => LanguageManager.Instance.GetString("View_ShadedEdges")
        };

        private static string GetViewText(ViewportStandardView view) => view switch
        {
            ViewportStandardView.Front => LanguageManager.Instance.GetString("View_Front"),
            ViewportStandardView.Back => LanguageManager.Instance.GetString("View_Back"),
            ViewportStandardView.Left => LanguageManager.Instance.GetString("View_Left"),
            ViewportStandardView.Right => LanguageManager.Instance.GetString("View_Right"),
            ViewportStandardView.Top => LanguageManager.Instance.GetString("View_Top"),
            ViewportStandardView.Bottom => LanguageManager.Instance.GetString("View_Bottom"),
            _ => LanguageManager.Instance.GetString("View_Isometric")
        };

        private void ModelEditorWindow_Closing(object sender, CancelEventArgs e)
        {
            if (!ConfirmSaveIfDirty())
                e.Cancel = true;
        }

        public void Dispose()
        {
            _agentPipeServer?.Dispose();
            _agentPipeServer = null;
            GC.SuppressFinalize(this);
        }

        public void SetPreviewContent(FrameworkElement content)
        {
            PreviewHost.Content = content ?? throw new ArgumentNullException(nameof(content));
        }
    }
}
