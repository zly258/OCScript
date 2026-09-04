using ModelScript.Application.Runtime;
using OcctNet;
using System;
using System.Drawing;
using System.Linq;
using System.Windows;

namespace ModelScript.Occt
{
    public partial class OcctPreviewControl : ICommandSceneSelectionController
    {
        private static readonly Color AssociationHighlightColor = Color.FromArgb(238, 96, 82);
        private bool _commandAssociationHooked;
        private string _selectedSceneCommandId;
        private string _hoverSceneCommandId;

        public event EventHandler<CommandSceneSelectionChangedEventArgs> CommandSelectionChanged;

        static OcctPreviewControl()
        {
            EventManager.RegisterClassHandler(
                typeof(OcctPreviewControl),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnCommandAssociationLoaded));
        }

        private static void OnCommandAssociationLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is OcctPreviewControl control)
                control.EnsureCommandAssociation();
        }

        private void EnsureCommandAssociation()
        {
            if (_commandAssociationHooked)
                return;
            _commandAssociationHooked = true;

            Viewport.SelectionChanged += OnSceneCommandSelectionChanged;
            Viewport.HoverHitChanged += OnSceneCommandHoverChanged;
            Viewport.FirstFrameRendered += OnCommandAssociationFirstFrameRendered;
            ApplyViewerHighlightColor();
        }

        private void OnCommandAssociationFirstFrameRendered(object sender, OcctFirstFrameRenderedEventArgs e) => ApplyViewerHighlightColor();

        private void ApplyViewerHighlightColor()
        {
            if (!IsViewportReady)
                return;
            Viewport.Engine.SetSelectionHighlightColor(AssociationHighlightColor);
            Viewport.Engine.SetHoverHighlightColor(AssociationHighlightColor);
            Viewport.Engine.SetSelectionHighlightMode(OcctHighlightMode.Shaded);
            Viewport.Engine.SetHoverHighlightMode(OcctHighlightMode.Shaded);
        }

        public bool SelectCommand(string commandId)
        {
            if (string.IsNullOrWhiteSpace(commandId)
                || !_pendingItems.Any(item => MatchesCommandOrBranch(item, commandId)))
            {
                ClearCommandSelection();
                return false;
            }

            if (string.Equals(_selectedSceneCommandId, commandId, StringComparison.OrdinalIgnoreCase))
                return true;

            _selectedSceneCommandId = commandId;
            ApplyCommandAssociationHighlight();
            return true;
        }

        public void ClearCommandSelection()
        {
            if (string.IsNullOrWhiteSpace(_selectedSceneCommandId))
                return;
            _selectedSceneCommandId = null;
            ApplyCommandAssociationHighlight();
        }

        private void OnSceneCommandSelectionChanged(object sender, OcctShape? selected)
        {
            if (!string.IsNullOrWhiteSpace(_edgeSelectionCommandId))
                return;

            string commandId = GetCommandIdFromOwner(selected);
            _selectedSceneCommandId = commandId;
            ApplyCommandAssociationHighlight();
            CommandSelectionChanged?.Invoke(this, new CommandSceneSelectionChangedEventArgs(commandId));
        }

        private void OnSceneCommandHoverChanged(object sender, OcctViewportHoverHitChangedEventArgs e)
        {
            string commandId = e?.Hit is OcctSelectionHitDetail hit
                ? GetCommandIdFromOwner(hit.Owner)
                : null;
            if (string.Equals(_hoverSceneCommandId, commandId, StringComparison.OrdinalIgnoreCase))
                return;

            _hoverSceneCommandId = commandId;
            ApplyCommandAssociationHighlight();
        }

        private string GetCommandIdFromOwner(IOcctObject owner)
        {
            if (owner == null || !IsViewportReady)
                return null;

            string tag = Viewport.Engine.GetApplicationTag(owner) ?? string.Empty;
            const string prefix = "modelscript:";
            if (!tag.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            int start = prefix.Length;
            int separator = tag.IndexOf(':', start);
            string commandId = separator < 0 ? tag.Substring(start) : tag.Substring(start, separator - start);
            return string.IsNullOrWhiteSpace(commandId) ? null : commandId;
        }

        private void ApplyCommandAssociationHighlight()
        {
            if (!IsViewportReady)
                return;

            OcctEngine engine = Viewport.Engine;
            using (engine.BeginDisplayBatch(fitAllOnDispose: false))
            {
                foreach (ViewerEntry entry in _viewerEntries.Values)
                {
                    bool visible = IsCommandVisible(entry.Item);
                    bool emphasized = visible &&
                        (MatchesCommandOrBranch(entry.Item, _selectedSceneCommandId)
                         || MatchesCommandOrBranch(entry.Item, _hoverSceneCommandId));

                    Color targetColor = emphasized
                        ? AssociationHighlightColor
                        : ParseColor(entry.Item.Color);

                    engine.SetObjectColor(entry.Main, targetColor);
                }
            }
            Viewport.RefreshNativeView();
        }
    }
}
