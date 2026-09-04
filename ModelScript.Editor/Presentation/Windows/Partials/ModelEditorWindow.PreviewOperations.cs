using ModelScript.Presentation.PropertyGrid;
using ModelScript.Presentation.Ribbon;
using ModelScript.Application.Services;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private RibbonToggleButton _previewModeButton;
        private Border _previewSaveBar;
        private Button _previewSaveButton;
        private bool _isPreviewMode;
        private bool _previewPreviousLiveRefresh;
        private ScriptParameterPreviewModel _previewParameterModel;

        private void InitializePreviewMode()
        {
            _previewModeButton = new RibbonToggleButton();
            _previewModeButton.SetResourceReference(RibbonToggleButton.HeaderProperty, "Button_PreviewMode");
            _previewModeButton.Checked += (sender, args) => SetPreviewMode(true);
            _previewModeButton.Unchecked += (sender, args) => SetPreviewMode(false);
            RibbonGroupRun.Items.Add(_previewModeButton);

            InitializePreviewPropertyActions();
            InitializeSceneOperations();
            TvScripts.PreviewMouseDoubleClick += BlockPreviewModeDoubleClick;
            TvCommands.PreviewMouseDoubleClick += BlockPreviewModeDoubleClick;
        }

        private void InitializePreviewPropertyActions()
        {
            if (PropertyHost?.Parent is not DockPanel propertyPanel)
                return;

            _previewSaveButton = new Button
            {
                Height = 28,
                MinWidth = 0,
                MinHeight = 0,
                Padding = new Thickness(10, 2, 10, 2),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            _previewSaveButton.SetResourceReference(ContentControl.ContentProperty, "Button_SavePreviewChanges");
            _previewSaveButton.Click += (sender, args) => SavePreviewChanges();

            _previewSaveBar = new Border
            {
                Visibility = Visibility.Collapsed,
                Padding = new Thickness(6, 4, 6, 3),
                Child = _previewSaveButton
            };
            DockPanel.SetDock(_previewSaveBar, Dock.Top);

            int propertyHostIndex = propertyPanel.Children.IndexOf(PropertyHost);
            propertyPanel.Children.Insert(propertyHostIndex < 0 ? propertyPanel.Children.Count : propertyHostIndex, _previewSaveBar);
        }

        private void BlockPreviewModeDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_isPreviewMode)
                e.Handled = true;
        }

        private void SetPreviewMode(bool enabled)
        {
            if (_isPreviewMode == enabled)
                return;

            _isPreviewMode = enabled;
            _liveRefreshTimer.Stop();

            if (enabled)
            {
                _previewPreviousLiveRefresh = BtnLiveRefresh.IsChecked == true;
                BtnLiveRefresh.IsChecked = false;
                BtnLiveRefresh.IsEnabled = false;
                if (_previewSaveBar != null)
                    _previewSaveBar.Visibility = Visibility.Visible;
                if (_previewSaveButton != null)
                    _previewSaveButton.IsEnabled = true;
            }
            else
            {
                _previewParameterModel = null;
                BtnLiveRefresh.IsEnabled = true;
                BtnLiveRefresh.IsChecked = _previewPreviousLiveRefresh;
                if (_previewSaveBar != null)
                    _previewSaveBar.Visibility = Visibility.Collapsed;
            }

            ApplyPreviewModeLock();
            RefreshPreviewPropertyGrid();
            StatusText.Text = enabled ? T("Status_PreviewModeEnabled") : T("Status_PreviewModeDisabled");
        }

        private void ApplyPreviewModeLock()
        {
            bool editable = !_isPreviewMode;

            RibbonGroupParametric.IsEnabled = editable;
            RibbonGroupGeometry.IsEnabled = editable;
            RibbonGroupPrimitives.IsEnabled = editable;
            RibbonGroupFeature.IsEnabled = editable;
            RibbonGroupTransform.IsEnabled = editable;
            RibbonGroupArray.IsEnabled = editable;
            RibbonGroupExamples.IsEnabled = editable;

            BtnRun.IsEnabled = editable;
            BtnRibbonNewScript.IsEnabled = editable;
            BtnOpenScriptMenu.IsEnabled = editable;
            BtnImportScript.IsEnabled = editable;
            BtnReload.IsEnabled = editable;

            TvScripts.AllowDrop = editable;
            TvCommands.AllowDrop = editable;
            TvCommands.IsEnabled = editable;
            CtxScripts.IsEnabled = editable;
            CtxCommands.IsEnabled = editable;

            if (_previewSaveButton != null)
                _previewSaveButton.IsEnabled = _isPreviewMode;
        }

        private void RefreshPreviewPropertyGrid()
        {
            if (_propertyGrid == null)
                return;

            if (_isPreviewMode)
            {
                ScriptInfo script = GetSelectedScript();
                if (script == null)
                {
                    _previewParameterModel = null;
                    BindPropertyObject(null);
                    return;
                }

                if (_previewParameterModel == null || !_previewParameterModel.IsForScript(script))
                    _previewParameterModel = new ScriptParameterPreviewModel(script);

                BindPropertyObject(_previewParameterModel);
                return;
            }

            TreeViewItem selectedNode = TvCommands.SelectedItem as TreeViewItem;
            if (ShouldShowPropertiesForCommandNode(selectedNode))
                BindPropertyObject(selectedNode.Tag);
            else
                BindPropertyObject(GetSelectedScript());
        }

        private void HandlePreviewScriptSelection()
        {
            if (!_isPreviewMode)
                return;

            // A preview parameter session belongs to exactly one script. Selecting another script
            // discards the old transient values and starts from the new script defaults.
            _previewParameterModel = null;
            RefreshPreviewPropertyGrid();
        }

        private void SavePreviewChanges()
        {
            ScriptInfo script = GetSelectedScript();
            if (!_isPreviewMode || script == null || _previewParameterModel == null)
                return;

            CommitPropertyGridEdit();
            if (!_previewParameterModel.HasChanges)
            {
                StatusText.Text = T("Status_PreviewNoChanges");
                RefreshPreviewModel();
                return;
            }

            Dictionary<ScriptParameterInfo, string> originalDefaults = _previewParameterModel.CaptureScriptDefaults();
            try
            {
                _previewParameterModel.ApplyToScript();
                ScriptModelContextService.Normalize(script);

                ScriptValidationResult result = _session.Save(script);
                if (!result.Success)
                {
                    ScriptParameterPreviewModel.RestoreScriptDefaults(originalDefaults);
                    ScriptModelContextService.Normalize(script);
                    StatusText.Text = T("Status_SaveValidationFailed");
                    LogWarning(result.GetMessage());
                    return;
                }

                _session.History.MarkSaved(script);
                ClearDirty();
                _previewParameterModel = new ScriptParameterPreviewModel(script);
                BindPropertyObject(_previewParameterModel);
                StatusText.Text = T("Status_PreviewChangesSaved");
                LogSuccess(StatusText.Text);

                // Saving a preview parameter is an explicit apply operation: persist first, then rebuild.
                RefreshPreviewModel();
            }
            catch (System.Exception ex)
            {
                ScriptParameterPreviewModel.RestoreScriptDefaults(originalDefaults);
                ScriptModelContextService.Normalize(script);
                StatusText.Text = T("Status_SaveFailed");
                AppendLog("ERROR", T("Log_SaveFailed", ex.Message));
            }
        }

        private void RefreshPreviewModel()
        {
            ScriptInfo script = GetSelectedScript();
            if (script == null)
            {
                StatusText.Text = T("Status_SelectScript");
                return;
            }

            if (_previewParameterModel == null || !_previewParameterModel.IsForScript(script))
            {
                _previewParameterModel = new ScriptParameterPreviewModel(script);
                BindPropertyObject(_previewParameterModel);
            }

            try
            {
                SetBusy(true, T("Status_RunningScript", script.Name));

                // Clicking Refresh is the only point at which transient values are applied to geometry.
                // The script document itself remains unchanged until Save Changes is clicked.
                CommitPropertyGridEdit();
                ScriptRunResult result = _session.Run(script, _previewParameterModel.BuildRuntimeValues());
                StatusText.Text = result.Message;

                if (!result.Success)
                {
                    LogWarning(result.Message);
                    return;
                }

                GetViewportController()?.Refresh();
                AppendLog("VIEW", T("Log_ViewRefreshed"));
            }
            catch (System.Exception ex)
            {
                StatusText.Text = T("Status_RunException");
                AppendLog("ERROR", T("Log_RunFailed", ex.Message));
            }
            finally
            {
                SetBusy(false, StatusText.Text);
                ApplyPreviewModeLock();
                BtnLiveRefresh.IsEnabled = false;
                BtnLiveRefresh.IsChecked = false;
            }
        }
    }
}
