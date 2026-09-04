using ModelScript.Application.Runtime;
using ModelScript.Application.Services;
using ModelScript.Models.Results;
using ModelScript.Presentation.Ribbon;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private bool _interactionEnhancementsQueued;
        private bool _interactionEnhancementsInitialized;
        private bool _restoringScriptSelection;
        private bool _syncingSceneTree;
        private bool _historyApplying;
        private TreeViewItem _acceptedScriptItem;
        private ICommandSceneSelectionController _sceneSelectionController;
        private DispatcherTimer _historyTimer;
        private DispatcherTimer _scriptSwitchDebounceTimer;
        private readonly Stack<string> _undoHistory = new();
        private readonly Stack<string> _redoHistory = new();
        private string _historyBaselineJson;
        private string _savedHistoryJson;
        private string _historyScriptId;

        private void InitializeInteractionEnhancements()
        {
            if (_interactionEnhancementsQueued)
                return;
            _interactionEnhancementsQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(InitializeInteractionEnhancementsCore));
        }

        private void InitializeInteractionEnhancementsCore()
        {
            if (_interactionEnhancementsInitialized)
                return;
            _interactionEnhancementsInitialized = true;

            _scriptSwitchDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(180)
            };
            _scriptSwitchDebounceTimer.Tick += (s, e) =>
            {
                _scriptSwitchDebounceTimer.Stop();
                RefreshSelectedScriptSceneOnSwitch();
            };



            RemovePanelHeaderIcon(TxtPanelProject);
            RemovePanelHeaderIcon(TxtPanelModelTree);
            RemovePanelHeaderIcon(TxtPanelProperties);
            RemovePanelHeaderIcon(TxtPanelLog);

            _sceneSelectionController = PreviewHost.Content as ICommandSceneSelectionController;
            if (_sceneSelectionController != null)
                _sceneSelectionController.CommandSelectionChanged += OnSceneCommandSelectionChanged;

            TvScripts.PreviewMouseLeftButtonDown += TvScripts_PreviewMouseLeftButtonDown_SafeSwitch;
            TvScripts.PreviewKeyDown += TvScripts_PreviewKeyDown_SafeSwitch;
            TvScripts.SelectedItemChanged += TvScripts_SelectedItemChanged_SafeSwitch;
            TvCommands.SelectedItemChanged += TvCommands_SelectedItemChanged_LinkScene;
            PreviewKeyDown += ModelEditorWindow_PreviewKeyDown_Shortcuts;

            AttachDirtyBlockedAction(BtnReload);
            AttachDirtyBlockedAction(BtnRibbonNewScript);
            AttachDirtyBlockedAction(BtnImportScript);
            AttachDirtyBlockedAction(MenuReloadLib);
            AttachDirtyBlockedAction(MenuNewScript);
            // 建筑构件
            AttachDirtyBlockedAction(MenuSampleWall);
            AttachDirtyBlockedAction(MenuSampleColumn);
            AttachDirtyBlockedAction(MenuSampleBeam);
            AttachDirtyBlockedAction(MenuSampleSlab);
            AttachDirtyBlockedAction(MenuSampleStaircase);
            AttachDirtyBlockedAction(MenuSampleDoor);
            AttachDirtyBlockedAction(MenuSampleWindow);

            // 管道与设备
            AttachDirtyBlockedAction(MenuSamplePipe);
            AttachDirtyBlockedAction(MenuSampleFlange);
            AttachDirtyBlockedAction(MenuSampleElbow);
            AttachDirtyBlockedAction(MenuSampleTee);
            AttachDirtyBlockedAction(MenuSampleCross);
            AttachDirtyBlockedAction(MenuSampleValve);
            AttachDirtyBlockedAction(MenuSampleInstrument);
            AttachDirtyBlockedAction(MenuSampleVessel);
            AttachDirtyBlockedAction(MenuSamplePump);

            // 机械构件
            AttachDirtyBlockedAction(MenuSampleGear);

            // 批量载入
            AttachDirtyBlockedAction(MenuInstallAllZh);
            AttachDirtyBlockedAction(MenuInstallAllEn);

            _historyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _historyTimer.Tick += (sender, args) => CaptureHistoryState();
            _historyTimer.Start();

            if (TvScripts.SelectedItem is TreeViewItem selected && selected.Tag is ScriptInfo script)
            {
                _acceptedScriptItem = selected;
                ResetHistoryBaseline(script);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(RefreshSelectedScriptSceneOnSwitch));
            }

            Closed += (sender, args) =>
            {
                _historyTimer?.Stop();
                if (_sceneSelectionController != null)
                    _sceneSelectionController.CommandSelectionChanged -= OnSceneCommandSelectionChanged;
            };
        }

        private static void RemovePanelHeaderIcon(TextBlock textBlock)
        {
            if (textBlock?.Parent is not Panel panel)
                return;

            UIElement[] decorations = panel.Children.Cast<UIElement>()
                .Where(child => !ReferenceEquals(child, textBlock))
                .ToArray();
            foreach (UIElement decoration in decorations)
                panel.Children.Remove(decoration);
        }

        private void AttachDirtyBlockedAction(UIElement element)
        {
            if (element != null)
                element.PreviewMouseLeftButtonDown += BlockActionWhenDirty;
        }

        private void BlockActionWhenDirty(object sender, MouseButtonEventArgs e)
        {
            if (!_isDirty)
                return;
            e.Handled = true;
            ReportSaveBeforeSwitch();
        }

        private void TvScripts_PreviewMouseLeftButtonDown_SafeSwitch(object sender, MouseButtonEventArgs e)
        {
            if (!_isDirty || _acceptedScriptItem == null)
                return;

            TreeViewItem target = _treeDragDropService.FindTreeViewItem(e.OriginalSource as DependencyObject);
            if (target == null || ReferenceEquals(target, _acceptedScriptItem))
                return;

            e.Handled = true;
            ReportSaveBeforeSwitch();
        }

        private void TvScripts_PreviewKeyDown_SafeSwitch(object sender, KeyEventArgs e)
        {
            if (!_isDirty)
                return;

            if (e.Key is Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown)
            {
                e.Handled = true;
                ReportSaveBeforeSwitch();
            }
        }

        private void TvScripts_SelectedItemChanged_SafeSwitch(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (_restoringScriptSelection)
                return;

            TreeViewItem next = e.NewValue as TreeViewItem;
            if (_isDirty && _acceptedScriptItem != null && !ReferenceEquals(next, _acceptedScriptItem))
            {
                ReportSaveBeforeSwitch();
                _restoringScriptSelection = true;
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    _acceptedScriptItem.IsSelected = true;
                    _acceptedScriptItem.BringIntoView();
                    _restoringScriptSelection = false;
                }));
                return;
            }

            _acceptedScriptItem = next?.Tag is ScriptInfo ? next : null;
            if (_acceptedScriptItem?.Tag is ScriptInfo script)
            {
                ResetHistoryBaseline(script);
                _scriptSwitchDebounceTimer?.Stop();
                if (BtnLiveRefresh?.IsChecked == true)
                {
                    _scriptSwitchDebounceTimer?.Start();
                }
                else
                {
                    RefreshSelectedScriptSceneOnSwitch();
                }
            }
            else
            {
                _scriptSwitchDebounceTimer?.Stop();
                _sceneSelectionController?.ClearCommandSelection();
                GetViewportController()?.ClearScene();
            }
        }

        private void ReportSaveBeforeSwitch()
        {
            StatusText.Text = T("Status_SaveBeforeSwitch");
        }

        private void RefreshSelectedScriptSceneOnSwitch()
        {
            if (_isPreviewMode)
            {
                RefreshPreviewModel();
                return;
            }

            ScriptInfo script = GetSelectedScript();
            if (script == null)
            {
                GetViewportController()?.ClearScene();
                return;
            }

            // 仅在开启【实时刷新】时，切换脚本才自动重新计算并构建 3D 场景；
            // 未开启【实时刷新】时，仅快速切换脚本数据和命令树，避免阻塞界面，由用户手动点击【运行】生成场景。
            if (BtnLiveRefresh?.IsChecked != true)
            {
                _sceneSelectionController?.ClearCommandSelection();
                GetViewportController()?.ClearScene();
                StatusText.Text = T("Status_ScriptSelectedManualRun", script.Name);
                return;
            }

            try
            {
                ScriptModelContextService.Normalize(script);
                ScriptRunResult result = _session.Run(script);
                StatusText.Text = result.Message;
                if (!result.Success)
                {
                    GetViewportController()?.ClearScene();
                }
                else
                {
                    _liveRefreshTimer.Stop();
                    FitViewport();
                }
            }
            catch (Exception ex)
            {
                GetViewportController()?.ClearScene();
                StatusText.Text = T("Status_LiveRefreshFailed", ex.Message);
            }
        }

        private void TvCommands_SelectedItemChanged_LinkScene(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            TreeViewItem item = e.NewValue as TreeViewItem;
            EnsureTreeItemVisible(item);
            UpdateEdgeFeaturePropertyActions();

            if (_syncingSceneTree || _sceneSelectionController == null)
                return;

            BaseCommand command = GetSceneCommandForObject(item?.Tag);
            if (command == null)
                _sceneSelectionController.ClearCommandSelection();
            else
                _sceneSelectionController.SelectCommand(command.Id);
        }

        private void OnSceneCommandSelectionChanged(object sender, CommandSceneSelectionChangedEventArgs e)
        {
            if (_syncingSceneTree || string.IsNullOrWhiteSpace(e?.CommandId))
                return;

            TreeViewItem target = FindCommandTreeItemById(e.CommandId);
            if (target == null)
                return;

            _syncingSceneTree = true;
            target.IsSelected = true;
            EnsureTreeItemVisible(target);
            _syncingSceneTree = false;
        }

        private TreeViewItem FindCommandTreeItemById(string commandId)
        {
            foreach (object root in TvCommands.Items)
            {
                if (root is TreeViewItem item)
                {
                    TreeViewItem found = FindCommandTreeItem(item, value =>
                        value is BaseCommand command && string.Equals(command.Id, commandId, StringComparison.OrdinalIgnoreCase));
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        private void SelectCommandTreeObject(object value)
        {
            if (value == null)
                return;

            foreach (object root in TvCommands.Items)
            {
                if (root is not TreeViewItem item)
                    continue;
                TreeViewItem found = FindCommandTreeItem(item, candidate => ReferenceEquals(candidate, value));
                if (found == null)
                    continue;
                found.IsSelected = true;
                EnsureTreeItemVisible(found);
                return;
            }
        }

        private static TreeViewItem FindCommandTreeItem(TreeViewItem node, Func<object, bool> predicate)
        {
            if (node == null)
                return null;
            if (predicate(node.Tag))
                return node;

            foreach (object child in node.Items)
            {
                if (child is not TreeViewItem childItem)
                    continue;
                TreeViewItem found = FindCommandTreeItem(childItem, predicate);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static void EnsureTreeItemVisible(TreeViewItem item)
        {
            if (item == null)
                return;

            ItemsControl parent = item.Parent as ItemsControl;
            while (parent is TreeViewItem parentItem)
            {
                parentItem.IsExpanded = true;
                parent = parentItem.Parent as ItemsControl;
            }
            item.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(item.BringIntoView));
        }

        private void ResetHistoryBaseline(ScriptInfo script)
        {
            _undoHistory.Clear();
            _redoHistory.Clear();
            _historyScriptId = script?.Id;
            _historyBaselineJson = SerializeScriptSafe(script);
            _savedHistoryJson = _historyBaselineJson;
        }

        private void CaptureHistoryState()
        {
            if (_historyApplying || _restoringScriptSelection)
                return;

            ScriptInfo script = GetSelectedScript();
            if (script == null)
                return;

            string current = SerializeScriptSafe(script);
            if (current == null)
                return;

            if (!string.Equals(_historyScriptId, script.Id, StringComparison.OrdinalIgnoreCase))
            {
                ResetHistoryBaseline(script);
                return;
            }

            if (_historyBaselineJson == null)
                _historyBaselineJson = current;
            else if (!string.Equals(current, _historyBaselineJson, StringComparison.Ordinal))
            {
                _undoHistory.Push(_historyBaselineJson);
                _historyBaselineJson = current;
                _redoHistory.Clear();
            }

            if (!_isDirty)
                _savedHistoryJson = current;
        }

        private static string SerializeScriptSafe(ScriptInfo script)
        {
            if (script == null)
                return null;
            try { return ScriptJsonSerializer.Serialize(script); }
            catch { return null; }
        }

        private void UndoEditorChange()
        {
            CaptureHistoryState();
            if (_undoHistory.Count == 0)
                return;

            ScriptInfo current = GetSelectedScript();
            string currentJson = SerializeScriptSafe(current);
            if (currentJson == null)
                return;

            string target = _undoHistory.Pop();
            _redoHistory.Push(currentJson);
            ApplyHistoryState(target);
        }

        private void RedoEditorChange()
        {
            if (_redoHistory.Count == 0)
                return;

            ScriptInfo current = GetSelectedScript();
            string currentJson = SerializeScriptSafe(current);
            if (currentJson == null)
                return;

            string target = _redoHistory.Pop();
            _undoHistory.Push(currentJson);
            ApplyHistoryState(target);
        }

        private void ApplyHistoryState(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || TvScripts.SelectedItem is not TreeViewItem scriptItem)
                return;

            ScriptInfo restored;
            try { restored = ScriptJsonSerializer.Deserialize(json); }
            catch { return; }

            _historyApplying = true;
            scriptItem.Tag = restored;
            _acceptedScriptItem = scriptItem;
            _historyScriptId = restored.Id;
            _historyBaselineJson = json;
            _isDirty = !string.Equals(json, _savedHistoryJson, StringComparison.Ordinal);
            TreeNodeHeaderService.SetHeader(scriptItem, restored.Name);
            BuildCommandTree();
            ApplyWindowTitle();
            RefreshSelectedScriptSceneOnSwitch();
            _historyApplying = false;
        }

        private void ModelEditorWindow_PreviewKeyDown_Shortcuts(object sender, KeyEventArgs e)
        {
            ModifierKeys modifiers = Keyboard.Modifiers;
            bool control = modifiers.HasFlag(ModifierKeys.Control);
            bool shift = modifiers.HasFlag(ModifierKeys.Shift);

            if (e.Key == Key.F1)
            {
                OpenHelpWindow();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F5)
            {
                RunSelectedScript();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Escape && _activeEdgeFeatureTransform != null)
            {
                FinishFeatureEdgeSelection();
                e.Handled = true;
                return;
            }
            if (control && e.Key == Key.S)
            {
                SaveSelectedScript();
                e.Handled = true;
                return;
            }
            if (control && e.Key == Key.F)
            {
                TbScriptSearch.Focus();
                TbScriptSearch.SelectAll();
                e.Handled = true;
                return;
            }
            if (control && e.Key == Key.N)
            {
                if (_isDirty) ReportSaveBeforeSwitch(); else CreateNewScript();
                e.Handled = true;
                return;
            }
            if (control && e.Key == Key.O)
            {
                OpenSelectedScript();
                e.Handled = true;
                return;
            }

            if (Keyboard.FocusedElement is TextBoxBase)
                return;

            if (control && e.Key == Key.Z && shift)
            {
                RedoEditorChange();
                e.Handled = true;
            }
            else if (control && e.Key == Key.Z)
            {
                UndoEditorChange();
                e.Handled = true;
            }
            else if (control && e.Key == Key.Y)
            {
                RedoEditorChange();
                e.Handled = true;
            }
        }
    }
}
