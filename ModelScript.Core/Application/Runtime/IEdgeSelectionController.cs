using ModelScript.Scripting.Common;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Runtime
{
    public enum SceneHighlightColor
    {
        Red,
        Yellow
    }

    public sealed class EdgeSelectionChangedEventArgs : EventArgs
    {
        public EdgeSelectionChangedEventArgs(string commandId, IReadOnlyList<EdgeTopologyReference> edgeReferences)
        {
            CommandId = commandId ?? string.Empty;
            EdgeReferences = edgeReferences ?? Array.Empty<EdgeTopologyReference>();
        }

        public string CommandId { get; }
        public IReadOnlyList<EdgeTopologyReference> EdgeReferences { get; }
    }

    public enum FeatureSelectionTargetMode
    {
        Edge,
        Face
    }

    public interface IEdgeSelectionController
    {
        SceneHighlightColor HighlightColor { get; }
        FeatureSelectionTargetMode SelectionMode { get; }
        event EventHandler<EdgeSelectionChangedEventArgs> EdgeSelectionChanged;
        void SetHighlightColor(SceneHighlightColor color);
        bool BeginEdgeSelection(string commandId, IEnumerable<EdgeTopologyReference> initialEdges = null);
        bool BeginEdgeSelection(string commandId, IEnumerable<EdgeTopologyReference> initialEdges, FeatureSelectionTargetMode mode);
        void EndEdgeSelection();
    }
}
