using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Transforms;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private Point _dragStart;
        private string _lastDragHint;

        private void TvCommands_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStart = e.GetPosition(TvCommands);
        }

        private void TvCommands_DragOver(object sender, DragEventArgs e)
        {
            TreeViewItem sourceItem = e.Data.GetData(typeof(TreeViewItem)) as TreeViewItem;
            TreeViewItem targetItem = _treeDragDropService.FindTreeViewItem(e.OriginalSource as DependencyObject);
            CommandDragDropResult validateResult = _commandTreeDragDropService.ValidateMove(sourceItem, targetItem, _paramNode);

            if (validateResult.Success)
            {
                e.Effects = DragDropEffects.Move;
                _treeDragDropService.SetDragOverItem(targetItem);
                SetDragHint(string.Empty);
            }
            else
            {
                e.Effects = DragDropEffects.None;
                _treeDragDropService.ClearDragOverItem();
                SetDragHint(validateResult.Message);
            }

            e.Handled = true;
        }

        private void TvCommands_DragLeave(object sender, DragEventArgs e)
        {
            _treeDragDropService.ClearDragOverItem();
            SetDragHint(string.Empty);
        }

        private void TvCommands_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                Point position = e.GetPosition(TvCommands);
                bool moved = Math.Abs(position.X - _dragStart.X) > SystemParameters.MinimumHorizontalDragDistance ||
                             Math.Abs(position.Y - _dragStart.Y) > SystemParameters.MinimumVerticalDragDistance;
                if (!moved)
                    return;

                TreeViewItem item = TvCommands.SelectedItem as TreeViewItem;
                if (item == null)
                    return;

                if (item.Tag is BaseCommand || item.Tag is BaseTransformCommand || item.Tag is ScriptParameterInfo)
                {
                    StatusText.Text = T("Status_DragToReorder");
                    DragDrop.DoDragDrop(TvCommands, item, DragDropEffects.Move);
                }
            }
            else if (e.LeftButton == MouseButtonState.Released)
            {
                _dragStart = e.GetPosition(TvCommands);
            }
        }

        private void TvCommands_Drop(object sender, DragEventArgs e)
        {
            _treeDragDropService.ClearDragOverItem();
            SetDragHint(string.Empty);

            TreeViewItem sourceItem = e.Data.GetData(typeof(TreeViewItem)) as TreeViewItem;
            TreeViewItem targetItem = _treeDragDropService.FindTreeViewItem(e.OriginalSource as DependencyObject);
            ScriptInfo scriptInfo = GetSelectedScript();

            CommandTreeExpandState expandState = CaptureCommandTreeExpandState();
            CommandDragDropResult dropResult = _commandTreeDragDropService.Drop(sourceItem, targetItem, scriptInfo, _paramNode, _commandEditService);
            StatusText.Text = dropResult.Message;
            if (!dropResult.Success)
                return;

            BuildCommandTree();
            RestoreCommandTreeExpandState(expandState);
            _session.RefreshValues();
            MarkDirty();
        }


        private CommandTreeExpandState CaptureCommandTreeExpandState()
        {
            CommandTreeExpandState state = new CommandTreeExpandState();
            state.ParameterNodeExpanded = _paramNode != null && _paramNode.IsExpanded;
            state.ShapeNodeExpanded = _shapeNode == null || _shapeNode.IsExpanded;

            CaptureExpandedTags(TvCommands.Items, state.ExpandedTags);
            return state;
        }

        private static void CaptureExpandedTags(ItemCollection items, HashSet<object> expandedTags)
        {
            if (items == null || expandedTags == null)
                return;

            foreach (object item in items)
            {
                TreeViewItem treeItem = item as TreeViewItem;
                if (treeItem == null)
                    continue;

                if (treeItem.IsExpanded && treeItem.Tag != null)
                    expandedTags.Add(treeItem.Tag);

                CaptureExpandedTags(treeItem.Items, expandedTags);
            }
        }

        private void RestoreCommandTreeExpandState(CommandTreeExpandState state)
        {
            if (state == null)
                return;

            if (_paramNode != null)
                _paramNode.IsExpanded = state.ParameterNodeExpanded;

            if (_shapeNode != null)
                _shapeNode.IsExpanded = state.ShapeNodeExpanded;

            RestoreExpandedTags(TvCommands.Items, state.ExpandedTags);
        }

        private static void RestoreExpandedTags(ItemCollection items, HashSet<object> expandedTags)
        {
            if (items == null || expandedTags == null)
                return;

            foreach (object item in items)
            {
                TreeViewItem treeItem = item as TreeViewItem;
                if (treeItem == null)
                    continue;

                if (treeItem.Tag != null && expandedTags.Contains(treeItem.Tag))
                    treeItem.IsExpanded = true;

                RestoreExpandedTags(treeItem.Items, expandedTags);
            }
        }

        private sealed class CommandTreeExpandState
        {
            public bool ParameterNodeExpanded { get; set; }
            public bool ShapeNodeExpanded { get; set; }
            public HashSet<object> ExpandedTags { get; private set; }

            public CommandTreeExpandState()
            {
                ExpandedTags = new HashSet<object>();
            }
        }

        private void SetDragHint(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                if (!string.IsNullOrWhiteSpace(_lastDragHint))
                    StatusText.Text = T("Status_Ready");
                _lastDragHint = string.Empty;
                return;
            }

            if (_lastDragHint == message)
                return;

            _lastDragHint = message;
            StatusText.Text = message;
        }
    }
}

