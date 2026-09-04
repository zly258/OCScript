using ModelScript.Application.Runtime;
using ModelScript.Scripting.Common;
using OcctNet;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace ModelScript.Occt
{
    public partial class OcctPreviewControl : IEdgeSelectionController
    {
        private string _edgeSelectionCommandId;
        private FeatureSelectionTargetMode _selectionTargetMode = FeatureSelectionTargetMode.Edge;
        private SceneHighlightColor _highlightColor = SceneHighlightColor.Red;
        private readonly Dictionary<string, EdgeTopologyReference> _selectedEdgeReferences = new(StringComparer.Ordinal);

        public SceneHighlightColor HighlightColor => _highlightColor;
        public FeatureSelectionTargetMode SelectionMode => _selectionTargetMode;
        public event EventHandler<EdgeSelectionChangedEventArgs> EdgeSelectionChanged;

        public void SetHighlightColor(SceneHighlightColor color)
        {
            _highlightColor = SceneHighlightColor.Red;
            if (IsViewportReady)
            {
                Viewport.Engine.SetSelectionHighlightColor(Color.Red);
                Viewport.Engine.SetHoverHighlightColor(Color.Red);
                Viewport.Engine.SetSelectionHighlightMode(OcctHighlightMode.Shaded);
                Viewport.Engine.SetHoverHighlightMode(OcctHighlightMode.Shaded);
            }
        }

        public bool BeginEdgeSelection(string commandId) => BeginEdgeSelection(commandId, null, FeatureSelectionTargetMode.Edge);
        public bool BeginEdgeSelection(string commandId, IEnumerable<EdgeTopologyReference> initialEdges) =>
            BeginEdgeSelection(commandId, initialEdges, FeatureSelectionTargetMode.Edge);

        public bool BeginEdgeSelection(string commandId, IEnumerable<EdgeTopologyReference> initialEdges, FeatureSelectionTargetMode mode)
        {
            if (!IsViewportReady || string.IsNullOrWhiteSpace(commandId))
                return false;

            bool found = _viewerEntries.Values.Any(entry => MatchesCommandOrBranch(entry.Item, commandId));
            if (!found)
                return false;

            EndEdgeSelection();
            _selectedEdgeReferences.Clear();
            if (initialEdges != null)
            {
                foreach (EdgeTopologyReference edge in initialEdges)
                {
                    if (edge != null)
                        _selectedEdgeReferences[TopologyReferenceKey(edge)] = edge;
                }
            }

            _edgeSelectionCommandId = commandId;
            _selectionTargetMode = mode;
            OcctEngine engine = Viewport.Engine;
            engine.ClearSelection();
            engine.SetSelectionHighlightColor(Color.Red);
            engine.SetHoverHighlightColor(Color.Red);
            engine.SetSelectionHighlightMode(OcctHighlightMode.Shaded);
            engine.SetHoverHighlightMode(OcctHighlightMode.Shaded);

            OcctSelectionMode activeMode = mode == FeatureSelectionTargetMode.Face
                ? OcctSelectionMode.Face
                : OcctSelectionMode.Edge;

            foreach (ViewerEntry entry in _viewerEntries.Values)
            {
                bool target = MatchesCommandOrBranch(entry.Item, commandId);
                engine.SetSelectionModeActive(entry.Main, OcctSelectionMode.Object, false, force: true);
                engine.SetSelectionModeActive(entry.Main, OcctSelectionMode.Edge, target && mode == FeatureSelectionTargetMode.Edge, force: true);
                engine.SetSelectionModeActive(entry.Main, OcctSelectionMode.Face, target && mode == FeatureSelectionTargetMode.Face, force: true);
                foreach (OcctShape edge in entry.Edges)
                {
                    engine.SetSelectionModeActive(edge, OcctSelectionMode.Object, false, force: true);
                    engine.SetSelectionModeActive(edge, OcctSelectionMode.Edge, false, force: true);
                    engine.SetSelectionModeActive(edge, OcctSelectionMode.Face, false, force: true);
                }
            }

            Viewport.PreviewPointerInput -= OnViewportPreviewPointerInputForEdgeSelection;
            Viewport.PreviewPointerInput += OnViewportPreviewPointerInputForEdgeSelection;
            Viewport.SelectionChanged -= OnEdgeSelectionChanged;
            Viewport.SelectionChanged += OnEdgeSelectionChanged;
            Viewport.RefreshNativeView();
            return true;
        }

        public void EndEdgeSelection()
        {
            Viewport.PreviewPointerInput -= OnViewportPreviewPointerInputForEdgeSelection;
            Viewport.SelectionChanged -= OnEdgeSelectionChanged;
            if (IsViewportReady)
            {
                OcctEngine engine = Viewport.Engine;
                engine.ClearSelection();
                foreach (ViewerEntry entry in _viewerEntries.Values)
                {
                    engine.SetSelectionModeActive(entry.Main, OcctSelectionMode.Edge, false, force: true);
                    engine.SetSelectionModeActive(entry.Main, OcctSelectionMode.Face, false, force: true);
                    engine.SetSelectionModeActive(entry.Main, OcctSelectionMode.Object, true, force: true);
                    foreach (OcctShape edge in entry.Edges)
                    {
                        engine.SetSelectionModeActive(edge, OcctSelectionMode.Edge, false, force: true);
                        engine.SetSelectionModeActive(edge, OcctSelectionMode.Face, false, force: true);
                        engine.SetSelectionModeActive(edge, OcctSelectionMode.Object, false, force: true);
                    }
                }
                Viewport.RefreshNativeView();
            }
            _edgeSelectionCommandId = null;
            _selectedEdgeReferences.Clear();
        }

        private void OnViewportPreviewPointerInputForEdgeSelection(object sender, OcctPointerInputEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_edgeSelectionCommandId) || !IsViewportReady)
                return;

            if (e.Button == OcctPointerButton.Left && e.Kind == OcctPointerInputKind.Released)
            {
                e.Handled = true;
                Viewport.Engine.Select(e.X, e.Y, appendSelection: true);
                SyncSelectedEdgesFromHits();
                Viewport.RefreshNativeView();
            }
        }

        private void OnEdgeSelectionChanged(object sender, OcctShape? selected)
        {
            SyncSelectedEdgesFromHits();
        }

        private void SyncSelectedEdgesFromHits()
        {
            if (string.IsNullOrWhiteSpace(_edgeSelectionCommandId) || !IsViewportReady)
                return;

            OcctEngine engine = Viewport.Engine;
            string expectedPrefix = "modelscript:" + _edgeSelectionCommandId + ":";

            Dictionary<string, EdgeTopologyReference> currentHits = new(StringComparer.Ordinal);
            foreach (OcctSelectionHit hit in engine.GetSelectedHits())
            {
                if (hit.Owner == null || hit.SubshapeIndex < 0)
                    continue;
                if (!(engine.GetApplicationTag(hit.Owner) ?? string.Empty).StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                ViewerEntry entry = _viewerEntries.Values.FirstOrDefault(candidate => candidate.Main.Id == hit.Owner.Id);
                if (entry?.Item?.SourceModel == null)
                    continue;

                if (hit.SubshapeType == OcctShapeType.Edge)
                {
                    IReadOnlyList<OcctModelShape> sourceEdges = entry.Item.SourceModel.GetEdges(entry.Item.Shape);
                    if (sourceEdges == null || hit.SubshapeIndex >= sourceEdges.Count)
                        continue;

                    OcctTopologyReference topologyReference = entry.Item.SourceModel.CreateTopologyReference(
                        entry.Item.Shape,
                        sourceEdges[hit.SubshapeIndex]);
                    EdgeTopologyReference mapped = OcctEdgeTopologyReferenceMapper.FromOcct(topologyReference);
                    currentHits[TopologyReferenceKey(mapped)] = mapped;
                }
                else if (hit.SubshapeType == OcctShapeType.Face)
                {
                    IReadOnlyList<OcctModelShape> sourceFaces = entry.Item.SourceModel.GetFaces(entry.Item.Shape);
                    if (sourceFaces == null || hit.SubshapeIndex >= sourceFaces.Count)
                        continue;

                    OcctModelShape selectedFace = sourceFaces[hit.SubshapeIndex];
                    IReadOnlyList<OcctModelShape> faceEdges = entry.Item.SourceModel.GetFaceEdges(selectedFace);
                    if (faceEdges != null)
                    {
                        foreach (OcctModelShape edge in faceEdges)
                        {
                            OcctTopologyReference topologyReference = entry.Item.SourceModel.CreateTopologyReference(
                                entry.Item.Shape,
                                edge);
                            EdgeTopologyReference mapped = OcctEdgeTopologyReferenceMapper.FromOcct(topologyReference);
                            currentHits[TopologyReferenceKey(mapped)] = mapped;
                        }
                    }
                }
            }

            _selectedEdgeReferences.Clear();
            foreach (KeyValuePair<string, EdgeTopologyReference> pair in currentHits)
                _selectedEdgeReferences[pair.Key] = pair.Value;

            EdgeTopologyReference[] selectedReferences = _selectedEdgeReferences.Values
                .OrderBy(value => value.RuntimeIndexHint)
                .ThenBy(value => TopologyReferenceKey(value), StringComparer.Ordinal)
                .ToArray();

            EdgeSelectionChanged?.Invoke(this, new EdgeSelectionChangedEventArgs(_edgeSelectionCommandId, selectedReferences));
        }

        private static string TopologyReferenceKey(EdgeTopologyReference value) => string.Join("|",
            value.CurveType,
            value.Measure.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.CenterX.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.CenterY.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.CenterZ.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.MinX.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.MinY.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.MinZ.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.MaxX.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.MaxY.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            value.MaxZ.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
    }
}
