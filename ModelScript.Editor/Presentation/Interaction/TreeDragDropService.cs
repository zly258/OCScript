using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ModelScript.Presentation.Interaction
{
    /// <summary>
    /// TreeView drag-over highlight helper service.
    /// </summary>
    public sealed class TreeDragDropService
    {
        private TreeViewItem _currentDragOverItem;

        public void SetDragOverItem(TreeViewItem item)
        {
            if (_currentDragOverItem == item)
                return;

            ClearDragOverItem();
            _currentDragOverItem = item;

            if (_currentDragOverItem != null)
            {
                _currentDragOverItem.Background = SystemColors.HighlightBrush;
                _currentDragOverItem.Foreground = SystemColors.HighlightTextBrush;
            }
        }

        public void ClearDragOverItem()
        {
            if (_currentDragOverItem == null)
                return;

            _currentDragOverItem.ClearValue(Control.BackgroundProperty);
            _currentDragOverItem.ClearValue(Control.ForegroundProperty);
            _currentDragOverItem = null;
        }

        public TreeViewItem FindTreeViewItem(DependencyObject source)
        {
            if (ReferenceEquals(source, _currentDragOverItem))
                return _currentDragOverItem;

            while (source != null && source is not TreeViewItem)
                source = VisualTreeHelper.GetParent(source);

            return source as TreeViewItem;
        }
    }
}
