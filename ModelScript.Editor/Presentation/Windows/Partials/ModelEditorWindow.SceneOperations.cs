using ModelScript.Application.Runtime;
using ModelScript.Application.Services;
using ModelScript.Models.Results;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private MenuItem _menuHideCommand;
        private MenuItem _menuShowCommand;
        private MenuItem _menuIsolateCommand;
        private MenuItem _menuShowAllCommands;
        private MenuItem _menuRefreshCommand;
        private readonly HashSet<string> _pendingCommandRefreshIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly DispatcherTimer _commandLiveRefreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(180)
        };

        private void InitializeSceneOperations()
        {
            _menuHideCommand = CreateSceneMenuItem("Menu_HideCommand", HideSelectedCommand);
            _menuShowCommand = CreateSceneMenuItem("Menu_ShowCommand", ShowSelectedCommand);
            _menuIsolateCommand = CreateSceneMenuItem("Menu_IsolateCommand", IsolateSelectedCommand);
            _menuShowAllCommands = CreateSceneMenuItem("Menu_ShowAllCommands", ShowAllCommands);
            _menuRefreshCommand = CreateSceneMenuItem("Menu_RefreshCommand", RefreshSelectedCommand);

            CtxCommands.Items.Add(new Separator());
            CtxCommands.Items.Add(_menuHideCommand);
            CtxCommands.Items.Add(_menuShowCommand);
            CtxCommands.Items.Add(_menuIsolateCommand);
            CtxCommands.Items.Add(_menuShowAllCommands);
            CtxCommands.Items.Add(_menuRefreshCommand);

            _commandLiveRefreshTimer.Tick += (sender, args) =>
            {
                _commandLiveRefreshTimer.Stop();
                string[] ids = _pendingCommandRefreshIds.ToArray();
                _pendingCommandRefreshIds.Clear();
                RefreshCommandIds(ids, commitEditor: false);
            };

            // A script switch is the one automatic camera-fit operation. The scene refresh is queued
            // at Background priority by the selection workflow; fit later at ContextIdle so the newly
            // generated scene is already present. Command edits and manual refreshes keep the camera.
            TvScripts.SelectedItemChanged += ScheduleFitAfterScriptSwitch;

            // PropertyGrid is created by the window Loaded handler. Attach after that initialization
            // so normal command edits can cancel the full live-refresh timer and use the branch path.
            Loaded += (sender, args) => Dispatcher.BeginInvoke(
                DispatcherPriority.ContextIdle,
                new Action(AttachIncrementalPropertyRefresh));
            Closed += (sender, args) => _commandLiveRefreshTimer.Stop();
        }

        private void ScheduleFitAfterScriptSwitch(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is not TreeViewItem scriptItem || scriptItem.Tag is not ScriptInfo)
                return;

            // 脚本切换时已由专门的 RefreshSelectedScriptSceneOnSwitch 流程执行场景构建与 FitViewport，此处停止普通选择事件排队的 liveRefreshTimer
            _liveRefreshTimer.Stop();
        }

        private void AttachIncrementalPropertyRefresh()
        {
            if (_propertyGrid == null)
                return;

            _propertyGrid.PropertyValueChanged += (sender, args) => HandleIncrementalPropertyValueChanged();
        }

        private void HandleIncrementalPropertyValueChanged()
        {
            if (_isPreviewMode || BtnLiveRefresh?.IsChecked != true)
                return;

            BaseCommand command = GetSceneCommandForObject(_currentPropertyObject);
            if (command == null || string.IsNullOrWhiteSpace(command.Id) || GetCommandSceneController() == null)
                return;

            // The normal dirty handler may have queued the conservative full refresh. Replace it for
            // direct command/transform edits with one dependency-branch rebuild and preserve camera state.
            _liveRefreshTimer.Stop();
            _pendingCommandRefreshIds.Add(command.Id);
            _commandLiveRefreshTimer.Stop();
            _commandLiveRefreshTimer.Start();
        }

        private static MenuItem CreateSceneMenuItem(string resourceKey, Action action)
        {
            MenuItem item = new MenuItem();
            item.SetResourceReference(HeaderedItemsControl.HeaderProperty, resourceKey);
            item.Click += (sender, args) => action();
            return item;
        }

        private ICommandSceneController GetCommandSceneController() =>
            _runtime as ICommandSceneController;

        private BaseCommand GetSelectedSceneCommand()
        {
            TreeViewItem item = TvCommands.SelectedItem as TreeViewItem;
            return GetSceneCommandForObject(item?.Tag);
        }

        private BaseCommand GetSceneCommandForObject(object value)
        {
            if (value is BaseCommand command)
                return command;

            if (value is BaseTransformCommand transform)
            {
                ScriptInfo script = GetSelectedScript();
                return (script?.InputCommands ?? new List<BaseCommand>())
                    .FirstOrDefault(owner => owner?.Transforms?.Contains(transform) == true);
            }

            return null;
        }

        private void HideSelectedCommand()
        {
            SetSelectedCommandVisibility(false);
        }

        private void ShowSelectedCommand()
        {
            SetSelectedCommandVisibility(true);
        }

        private void SetSelectedCommandVisibility(bool visible)
        {
            BaseCommand command = GetSelectedSceneCommand();
            ICommandSceneController controller = GetCommandSceneController();
            if (command == null || controller == null)
                return;

            controller.SetCommandVisible(command.Id, visible);
            GetViewportController()?.Refresh();
        }

        private void IsolateSelectedCommand()
        {
            BaseCommand command = GetSelectedSceneCommand();
            ICommandSceneController controller = GetCommandSceneController();
            if (command == null || controller == null)
                return;

            controller.IsolateCommand(command.Id);
            GetViewportController()?.Refresh();
        }

        private void ShowAllCommands()
        {
            ICommandSceneController controller = GetCommandSceneController();
            if (controller == null)
                return;

            controller.ShowAllCommands();
            GetViewportController()?.Refresh();
        }

        private void RefreshSelectedCommand()
        {
            BaseCommand command = GetSelectedSceneCommand();
            if (command == null)
                return;
            RefreshCommandIds(new[] { command.Id }, commitEditor: true);
        }

        private void RefreshCommandIds(IEnumerable<string> commandIds, bool commitEditor)
        {
            ScriptInfo script = GetSelectedScript();
            ICommandSceneController controller = GetCommandSceneController();
            string[] ids = (commandIds ?? Array.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (script == null || controller == null || ids.Length == 0)
                return;

            try
            {
                if (commitEditor)
                    CommitPropertyGridEdit();

                _commandLiveRefreshTimer.Stop();
                foreach (string id in ids)
                    _pendingCommandRefreshIds.Remove(id);

                // Direct command/transform edits do not change the parameter/expression value set.
                // Normalize lightweight runtime scopes, then let the transactional OCCT branch refresh
                // rebuild only affected dependency roots. Avoid a second whole-script ValidateForRun +
                // Attach/value rebuild before every local geometry update.
                ScriptModelContextService.Normalize(script);
                ScriptRunResult result = controller.RefreshCommands(
                    script,
                    _session.GetValues(),
                    ids);
                StatusText.Text = result.Message;
                if (!result.Success)
                {
                    LogWarning(result.Message);
                    return;
                }

                GetViewportController()?.Refresh();
                AppendLog("VIEW", result.Message);
            }
            catch (Exception ex)
            {
                StatusText.Text = T("Status_LiveRefreshFailed", ex.Message);
                AppendLog("ERROR", StatusText.Text);
            }
        }
    }
}
