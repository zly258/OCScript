using ModelScript.Application.Runtime;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Transforms;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private bool _featureUiInitialized;
        private bool _edgeFeatureTypeChanging;
        private IEdgeSelectionController _edgeSelectionController;
        private EdgeFeatureTransformCommand _activeEdgeFeatureTransform;
        private BaseCommand _activeEdgeFeatureOwner;
        private Border _edgeFeaturePropertyBar;
        private ComboBox _edgeFeatureTypeSelector;
        private Button _selectFeatureEdgesButton;
        private Button _selectFeatureFacesButton;
        private Button _clearFeatureEdgesButton;
        private Button _finishFeatureEdgesButton;

        static ModelEditorWindow()
        {
            EventManager.RegisterClassHandler(
                typeof(ModelEditorWindow),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnFeatureUiLoaded));
        }

        private static void OnFeatureUiLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not ModelEditorWindow window)
                return;

            window.InitializeFeatureUi();
            window.InitializeInteractionEnhancements();
        }

        private void InitializeFeatureUi()
        {
            if (_featureUiInitialized)
                return;
            _featureUiInitialized = true;

            _edgeSelectionController = PreviewHost.Content as IEdgeSelectionController;
            if (_edgeSelectionController != null)
            {
                _edgeSelectionController.EdgeSelectionChanged += OnFeatureEdgeSelectionChanged;
                _edgeSelectionController.SetHighlightColor(SceneHighlightColor.Red);
            }

            TvCommands.SelectedItemChanged += (sender, args) => UpdateEdgeFeaturePropertyActions();
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
            {
                PreparePropertyPanelForGeometryEditing();
                EnsureEdgeFeaturePropertyActions();
                UpdateEdgeFeaturePropertyActions();
            }));

            Closed += (sender, args) =>
            {
                if (_edgeSelectionController != null)
                    _edgeSelectionController.EdgeSelectionChanged -= OnFeatureEdgeSelectionChanged;
            };
        }

        private void PreparePropertyPanelForGeometryEditing()
        {
            if (PropertyHost?.Parent is not DockPanel propertyPanel
                || propertyPanel.Parent is not Border propertyBorder
                || propertyBorder.Parent is not Grid editorGrid
                || editorGrid.ColumnDefinitions.Count <= 6)
            {
                return;
            }

            ColumnDefinition propertyColumn = editorGrid.ColumnDefinitions[6];
            propertyColumn.MinWidth = Math.Max(propertyColumn.MinWidth, 340);
            if (propertyColumn.Width.IsAbsolute && propertyColumn.Width.Value < 390)
                propertyColumn.Width = new GridLength(390);
        }

        private void SetSceneHighlightColor(SceneHighlightColor color)
        {
            _edgeSelectionController ??= PreviewHost.Content as IEdgeSelectionController;
            _edgeSelectionController?.SetHighlightColor(SceneHighlightColor.Red);
            StatusText.Text = T("Status_HighlightRed");
        }

        private void EnsureEdgeFeaturePropertyActions()
        {
            if (_edgeFeaturePropertyBar != null || _propertyGrid == null)
                return;

            _edgeFeatureTypeSelector = new ComboBox
            {
                Width = 104,
                MinHeight = 26,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            ComboBoxItem filletItem = new ComboBoxItem { Tag = false };
            filletItem.SetResourceReference(ContentControl.ContentProperty, "EdgeFeature_TypeFillet");
            ComboBoxItem chamferItem = new ComboBoxItem { Tag = true };
            chamferItem.SetResourceReference(ContentControl.ContentProperty, "EdgeFeature_TypeChamfer");
            _edgeFeatureTypeSelector.Items.Add(filletItem);
            _edgeFeatureTypeSelector.Items.Add(chamferItem);
            _edgeFeatureTypeSelector.SelectionChanged += EdgeFeatureTypeSelector_SelectionChanged;

            _selectFeatureEdgesButton = new Button { MinHeight = 26, Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 4, 0) };
            _selectFeatureEdgesButton.SetResourceReference(ContentControl.ContentProperty, "Menu_SelectFeatureEdges");
            _selectFeatureEdgesButton.Click += (sender, args) => BeginSelectedFeatureEdgeSelection(FeatureSelectionTargetMode.Edge);

            _selectFeatureFacesButton = new Button { MinHeight = 26, Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 4, 0) };
            _selectFeatureFacesButton.SetResourceReference(ContentControl.ContentProperty, "Menu_SelectFeatureFaces");
            _selectFeatureFacesButton.Click += (sender, args) => BeginSelectedFeatureEdgeSelection(FeatureSelectionTargetMode.Face);

            _clearFeatureEdgesButton = new Button { MinHeight = 26, Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(0, 0, 4, 0) };
            _clearFeatureEdgesButton.SetResourceReference(ContentControl.ContentProperty, "Menu_ClearFeatureEdges");
            _clearFeatureEdgesButton.Click += (sender, args) => ClearSelectedFeatureEdges();

            _finishFeatureEdgesButton = new Button { MinHeight = 26, Padding = new Thickness(8, 2, 8, 2) };
            _finishFeatureEdgesButton.SetResourceReference(ContentControl.ContentProperty, "Menu_FinishFeatureEdges");
            _finishFeatureEdgesButton.Click += (sender, args) => FinishFeatureEdgeSelection();

            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(_edgeFeatureTypeSelector);
            row.Children.Add(_selectFeatureEdgesButton);
            row.Children.Add(_selectFeatureFacesButton);
            row.Children.Add(_clearFeatureEdgesButton);
            row.Children.Add(_finishFeatureEdgesButton);

            _edgeFeaturePropertyBar = new Border
            {
                Padding = new Thickness(6),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = row,
                Visibility = Visibility.Collapsed
            };
            _edgeFeaturePropertyBar.SetResourceReference(Border.BorderBrushProperty, "BrushDivider");
            _edgeFeaturePropertyBar.SetResourceReference(Border.BackgroundProperty, "BrushPanelBackground");

            UIElement editor = PropertyHost.Content as UIElement;
            PropertyHost.Content = null;
            DockPanel host = new DockPanel();
            DockPanel.SetDock(_edgeFeaturePropertyBar, Dock.Top);
            host.Children.Add(_edgeFeaturePropertyBar);
            if (editor != null)
                host.Children.Add(editor);
            PropertyHost.Content = host;
        }

        private void UpdateEdgeFeaturePropertyActions()
        {
            if (_edgeFeaturePropertyBar == null)
                return;

            EdgeFeatureTransformCommand feature = (TvCommands.SelectedItem as TreeViewItem)?.Tag as EdgeFeatureTransformCommand;
            _edgeFeaturePropertyBar.Visibility = feature == null ? Visibility.Collapsed : Visibility.Visible;
            if (feature == null)
                return;

            _edgeFeatureTypeChanging = true;
            _edgeFeatureTypeSelector.SelectedIndex = feature is ChamferCommand ? 1 : 0;
            _edgeFeatureTypeChanging = false;
            _finishFeatureEdgesButton.IsEnabled = _activeEdgeFeatureTransform != null;
            _clearFeatureEdgesButton.IsEnabled = (feature.EdgeReferences?.Count ?? 0) > 0;
        }

        private void EdgeFeatureTypeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_edgeFeatureTypeChanging || _edgeFeatureTypeSelector?.SelectedItem is not ComboBoxItem option)
                return;
            if ((TvCommands.SelectedItem as TreeViewItem)?.Tag is not EdgeFeatureTransformCommand current)
                return;

            bool useChamfer = option.Tag is true;
            if ((useChamfer && current is ChamferCommand) || (!useChamfer && current is FilletCommand))
                return;

            BaseCommand owner = GetSceneCommandForObject(current);
            int index = owner?.Transforms?.IndexOf(current) ?? -1;
            if (owner == null || index < 0)
                return;

            if (ReferenceEquals(_activeEdgeFeatureTransform, current))
                FinishFeatureEdgeSelection();

            string size = current is FilletCommand fillet ? fillet.Radius
                : current is ChamferCommand chamfer ? chamfer.Distance
                : "5";
            EdgeFeatureTransformCommand replacement = useChamfer
                ? ScriptCommandFactory.CreateTransform<ChamferCommand>()
                : ScriptCommandFactory.CreateTransform<FilletCommand>();
            replacement.Name = current.Name;
            replacement.AllEdges = current.AllEdges;
            replacement.EdgeReferences = current.EdgeReferences?.ToList() ?? new();
            if (replacement is FilletCommand newFillet)
                newFillet.Radius = size;
            else if (replacement is ChamferCommand newChamfer)
                newChamfer.Distance = size;

            owner.Transforms[index] = replacement;
            MarkDirtyWithoutLiveRefresh();
            BuildCommandTree();
            SelectCommandTreeObject(replacement);
            RefreshCommandIds(new[] { owner.Id }, commitEditor: false);
        }

        private void BeginSelectedFeatureEdgeSelection(FeatureSelectionTargetMode mode = FeatureSelectionTargetMode.Edge)
        {
            if (TvCommands.SelectedItem is not TreeViewItem item || item.Tag is not EdgeFeatureTransformCommand feature)
            {
                StatusText.Text = T("Status_SelectEdgeFeatureTransform");
                return;
            }

            BaseCommand owner = GetSceneCommandForObject(feature);
            if (owner == null)
                return;

            _edgeSelectionController ??= PreviewHost.Content as IEdgeSelectionController;
            if (_edgeSelectionController == null)
            {
                StatusText.Text = T("Status_EdgeSelectionUnavailable");
                return;
            }

            feature.AllEdges = false;
            _activeEdgeFeatureTransform = feature;
            _activeEdgeFeatureOwner = owner;
            RefreshCommandIds(new[] { owner.Id }, commitEditor: true);

            if (!_edgeSelectionController.BeginEdgeSelection(owner.Id, feature.EdgeReferences, mode))
            {
                _activeEdgeFeatureTransform = null;
                _activeEdgeFeatureOwner = null;
                StatusText.Text = T("Status_EdgeSelectionUnavailable");
                UpdateEdgeFeaturePropertyActions();
                return;
            }

            BindPropertyObject(feature);
            UpdateEdgeFeaturePropertyActions();
            StatusText.Text = mode == FeatureSelectionTargetMode.Face
                ? T("Status_SelectFeatureFaces")
                : T("Status_SelectFeatureEdges");
        }

        private void ClearSelectedFeatureEdges()
        {
            if ((TvCommands.SelectedItem as TreeViewItem)?.Tag is not EdgeFeatureTransformCommand feature)
                return;

            feature.EdgeReferences?.Clear();
            feature.AllEdges = false;
            BaseCommand owner = GetSceneCommandForObject(feature);
            if (_activeEdgeFeatureTransform != null)
            {
                _edgeSelectionController?.EndEdgeSelection();
                _activeEdgeFeatureTransform = null;
                _activeEdgeFeatureOwner = null;
            }

            _propertyGrid?.Refresh();
            MarkDirtyWithoutLiveRefresh();
            if (owner != null)
                RefreshCommandIds(new[] { owner.Id }, commitEditor: true);
            UpdateEdgeFeaturePropertyActions();
            StatusText.Text = T("Status_FeatureEdgesSelected", 0);
        }

        private void OnFeatureEdgeSelectionChanged(object sender, EdgeSelectionChangedEventArgs e)
        {
            if (_activeEdgeFeatureTransform == null || _activeEdgeFeatureOwner == null
                || !string.Equals(e.CommandId, _activeEdgeFeatureOwner.Id, StringComparison.OrdinalIgnoreCase))
                return;

            _activeEdgeFeatureTransform.EdgeReferences = e.EdgeReferences.ToList();
            _propertyGrid?.Refresh();
            MarkDirtyWithoutLiveRefresh();
            StatusText.Text = T("Status_FeatureEdgesSelected", _activeEdgeFeatureTransform.EdgeReferences.Count);
        }

        private void FinishFeatureEdgeSelection()
        {
            if (_activeEdgeFeatureTransform == null || _activeEdgeFeatureOwner == null)
                return;

            BaseCommand owner = _activeEdgeFeatureOwner;
            _edgeSelectionController?.EndEdgeSelection();
            _activeEdgeFeatureTransform = null;
            _activeEdgeFeatureOwner = null;
            RefreshCommandIds(new[] { owner.Id }, commitEditor: true);
            UpdateEdgeFeaturePropertyActions();
            StatusText.Text = T("Status_FeatureEdgeSelectionFinished");
        }

        private void MarkDirtyWithoutLiveRefresh()
        {
            _liveRefreshTimer.Stop();
            if (_isDirty)
                return;
            _isDirty = true;
            ApplyWindowTitle();
        }
    }
}
