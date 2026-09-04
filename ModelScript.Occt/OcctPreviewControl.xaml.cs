using ModelScript.Localization;
using ModelScript.Application.Runtime;
using OcctNet;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ModelScript.Occt
{
    public partial class OcctPreviewControl : UserControl
    {
        private sealed class ViewerEntry
        {
            public OcctPreviewItem Item { get; set; }
            public OcctShape Main { get; set; }
            public List<OcctShape> Edges { get; } = new();
        }

        private OcctPreviewItem[] _pendingItems = Array.Empty<OcctPreviewItem>();
        private readonly Dictionary<string, ViewerEntry> _viewerEntries = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _hiddenCommandIds = new(StringComparer.OrdinalIgnoreCase);
        private string _isolatedCommandId;
        private ViewportVisualStyle _visualStyle = ViewportVisualStyle.ShadedWithEdges;

        public OcctPreviewControl()
        {
            InitializeComponent();
            Viewport.InitialOptions = new OcctViewportInitializationOptions
            {
                ViewOrientation = OcctViewOrientation.Isometric,
                ViewCubeVisible = false,
                TriedronVisible = true
            };
            Viewport.FirstFrameRendered += OnFirstFrameRendered;
        }

        public ViewportVisualStyle VisualStyle => _visualStyle;
        public bool HasModel => _pendingItems.Length > 0;
        private bool IsViewportReady => Viewport.IsEngineInitialized && Viewport.RenderReady;

        internal void Display(IReadOnlyList<OcctPreviewItem> items)
        {
            _pendingItems = NormalizeItems(items);
            if (IsViewportReady)
                SynchronizeScene(_pendingItems, null, fit: false);
        }

        internal void UpdateBranches(List<OcctPreviewItem> allItems, HashSet<string> changedBranchIds)
        {
            _pendingItems = NormalizeItems(allItems);
            if (!IsViewportReady)
                return;

            HashSet<string> branches = changedBranchIds == null
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(changedBranchIds.Where(x => !string.IsNullOrWhiteSpace(x)), StringComparer.OrdinalIgnoreCase);
            if (branches.Count == 0)
                return;

            SynchronizeScene(_pendingItems, branches, fit: false);
        }

        public bool SetCommandVisible(string commandId, bool visible)
        {
            if (string.IsNullOrWhiteSpace(commandId))
                return false;

            bool exists = _pendingItems.Any(item => MatchesCommandOrBranch(item, commandId));
            if (!exists)
                return false;

            if (visible) _hiddenCommandIds.Remove(commandId);
            else _hiddenCommandIds.Add(commandId);
            ApplyVisibility();
            return true;
        }

        public bool IsolateCommand(string commandId)
        {
            if (string.IsNullOrWhiteSpace(commandId)
                || !_pendingItems.Any(item => MatchesCommandOrBranch(item, commandId)))
                return false;

            _isolatedCommandId = commandId;
            ApplyVisibility();
            return true;
        }

        public void ShowAllCommands()
        {
            _hiddenCommandIds.Clear();
            _isolatedCommandId = null;
            ApplyVisibility();
        }

        public void Clear()
        {
            _pendingItems = Array.Empty<OcctPreviewItem>();
            _viewerEntries.Clear();
            _hiddenCommandIds.Clear();
            _isolatedCommandId = null;
            if (!IsViewportReady) return;
            Viewport.Engine.Clear();
            Viewport.RefreshNativeView();
        }

        public void FitAll()
        {
            if (!IsViewportReady) return;
            Viewport.Engine.FitAll();
            Viewport.RefreshNativeView();
        }

        public void Refresh()
        {
            if (!IsViewportReady) return;
            Viewport.RefreshNativeView();
        }

        public void SetVisualStyle(ViewportVisualStyle style)
        {
            _visualStyle = style;
            if (!IsViewportReady) return;

            using (Viewport.Engine.BeginDisplayBatch(fitAllOnDispose: false))
            {
                foreach (ViewerEntry entry in _viewerEntries.Values)
                {
                    if (_visualStyle == ViewportVisualStyle.ShadedWithEdges && entry.Edges.Count == 0)
                        RebuildEdges(Viewport.Engine, entry);
                    ApplyEntryAppearance(Viewport.Engine, entry);
                }
            }
            Viewport.RefreshNativeView();
        }

        public void SetStandardView(ViewportStandardView view)
        {
            if (!IsViewportReady) return;
            Viewport.Engine.SetView(view switch
            {
                ViewportStandardView.Front => OcctViewOrientation.Front,
                ViewportStandardView.Back => OcctViewOrientation.Back,
                ViewportStandardView.Left => OcctViewOrientation.Left,
                ViewportStandardView.Right => OcctViewOrientation.Right,
                ViewportStandardView.Top => OcctViewOrientation.Top,
                ViewportStandardView.Bottom => OcctViewOrientation.Bottom,
                _ => OcctViewOrientation.Isometric
            });
            Viewport.RefreshNativeView();
        }

        public void ExportModel(string filePath)
        {
            EnsureExportReady(filePath);
            string extension = Path.GetExtension(filePath).ToLowerInvariant();
            bool isStep = extension switch
            {
                ".stp" or ".step" => true,
                ".igs" or ".iges" => false,
                _ => throw new NotSupportedException(LanguageManager.Instance.GetString("Runtime_UnsupportedExportExtension", extension))
            };
            ExportPrimaryOnly(filePath, isStep);
        }

        private void ExportPrimaryOnly(string filePath, bool isStep)
        {
            // Export is intentionally isolated from the interactive incremental scene. Rebuild a
            // temporary primary-only viewer snapshot, export it, then restore the cached scene.
            OcctEngine engine = Viewport.Engine;
            engine.Clear();
            _viewerEntries.Clear();
            using (engine.BeginDisplayBatch(fitAllOnDispose: false))
            {
                foreach (OcctPreviewItem item in _pendingItems)
                {
                    OcctShape main = CreateViewerShape(engine, item);
                    ConfigureMainObject(engine, main, item, forceShaded: true);
                }
            }

            try
            {
                if (isStep) engine.ExportAllStep(filePath);
                else engine.ExportAllIges(filePath);
            }
            finally
            {
                engine.Clear();
                _viewerEntries.Clear();
                SynchronizeScene(_pendingItems, null, fit: false);
            }
        }

        private void EnsureExportReady(string filePath)
        {
            if (!HasModel) throw new InvalidOperationException(LanguageManager.Instance.GetString("Runtime_NoModelToExport"));
            if (!IsViewportReady) throw new InvalidOperationException(LanguageManager.Instance.GetString("Runtime_ViewportNotReady"));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException(LanguageManager.Instance.GetString("Runtime_ExportPathEmpty"), nameof(filePath));
            string directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        }

        private void OnFirstFrameRendered(object sender, OcctFirstFrameRenderedEventArgs e)
        {
            if (IsViewportReady)
            {
                Viewport.Engine.SetSelectionHighlightMode(OcctHighlightMode.Shaded);
                Viewport.Engine.SetHoverHighlightMode(OcctHighlightMode.Shaded);
                Viewport.Engine.SetTriedron(new OcctTriedronOptions
                {
                    Visible = true,
                    Position = OcctCornerPosition.LeftLower,
                    Scale = 0.08,
                    Color = Color.White
                });
            }
            SynchronizeScene(_pendingItems, null, fit: true);
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
            {
                if (IsViewportReady)
                    Viewport.RefreshNativeView();
            }));
        }

        private void SynchronizeScene(OcctPreviewItem[] items, HashSet<string> branchFilter, bool fit)
        {
            if (!IsViewportReady)
                return;

            OcctEngine engine = Viewport.Engine;
            bool affectsAll = branchFilter == null;
            Dictionary<string, OcctPreviewItem> incoming = items
                .Where(item => affectsAll || branchFilter.Contains(item.BranchId))
                .ToDictionary(item => item.SceneKey, item => item, StringComparer.OrdinalIgnoreCase);

            string[] staleKeys = _viewerEntries
                .Where(pair => (affectsAll || branchFilter.Contains(pair.Value.Item.BranchId)) && !incoming.ContainsKey(pair.Key))
                .Select(pair => pair.Key)
                .ToArray();

            using (engine.BeginDisplayBatch(fitAllOnDispose: false))
            {
                foreach (string key in staleKeys)
                    RemoveEntry(engine, key);

                foreach (KeyValuePair<string, OcctPreviewItem> pair in incoming)
                {
                    if (_viewerEntries.TryGetValue(pair.Key, out ViewerEntry entry))
                        UpdateEntry(engine, entry, pair.Value);
                    else
                        _viewerEntries[pair.Key] = CreateEntry(engine, pair.Value);
                }
            }

            if (fit && _viewerEntries.Count > 0)
                engine.FitAll();
            Viewport.RefreshNativeView();
        }

        private ViewerEntry CreateEntry(OcctEngine engine, OcctPreviewItem item)
        {
            ViewerEntry entry = new ViewerEntry
            {
                Item = item,
                Main = CreateViewerShape(engine, item)
            };
            ConfigureMainObject(engine, entry.Main, item);
            RebuildEdges(engine, entry);
            ApplyEntryAppearance(engine, entry);
            return entry;
        }

        private void UpdateEntry(OcctEngine engine, ViewerEntry entry, OcctPreviewItem item)
        {
            entry.Item = item;
            engine.UpdateShape(entry.Main, item.SourceModel, item.Shape, OcctShapeUpdateOptions.PreserveAll);
            ConfigureMainObject(engine, entry.Main, item);
            RebuildEdges(engine, entry);
            ApplyEntryAppearance(engine, entry);
        }

        private void RebuildEdges(OcctEngine engine, ViewerEntry entry)
        {
            if (entry.Edges.Count > 0)
            {
                engine.Delete(entry.Edges.Select(edge => (IOcctObject)edge));
                entry.Edges.Clear();
            }

            if (_visualStyle != ViewportVisualStyle.ShadedWithEdges)
                return;

            foreach (OcctModelShape edge in entry.Item.SourceModel.GetEdges(entry.Item.Shape))
            {
                OcctPreviewItem edgeItem = new OcctPreviewItem
                {
                    SourceModel = entry.Item.SourceModel,
                    Shape = edge,
                    CommandId = entry.Item.CommandId,
                    BranchId = entry.Item.BranchId,
                    SceneKey = entry.Item.SceneKey,
                    Name = entry.Item.Name,
                    Color = entry.Item.Color,
                    Index = entry.Item.Index
                };
                OcctShape viewerEdge = CreateViewerShape(engine, edgeItem);
                engine.SetObjectDisplayMode(viewerEdge, OcctDisplayMode.Wireframe);
                engine.SetObjectColor(viewerEdge, Color.FromArgb(55, 60, 66));
                engine.SetObjectLineWidth(viewerEdge, 1.0);
                entry.Edges.Add(viewerEdge);
            }
        }

        private void RemoveEntry(OcctEngine engine, string key)
        {
            if (!_viewerEntries.TryGetValue(key, out ViewerEntry entry))
                return;

            IEnumerable<IOcctObject> objects = new[] { (IOcctObject)entry.Main }
                .Concat(entry.Edges.Select(edge => (IOcctObject)edge));
            engine.Delete(objects);
            _viewerEntries.Remove(key);
        }

        private void ApplyVisibility()
        {
            if (!IsViewportReady)
                return;

            OcctEngine engine = Viewport.Engine;
            using (engine.BeginDisplayBatch(fitAllOnDispose: false))
            {
                foreach (ViewerEntry entry in _viewerEntries.Values)
                    ApplyEntryAppearance(engine, entry);
            }
            Viewport.RefreshNativeView();
        }

        private void ApplyEntryAppearance(OcctEngine engine, ViewerEntry entry)
        {
            bool commandVisible = IsCommandVisible(entry.Item);
            engine.SetObjectVisible(entry.Main, commandVisible);

            if (_visualStyle == ViewportVisualStyle.Wireframe)
            {
                engine.SetObjectDisplayMode(entry.Main, OcctDisplayMode.Wireframe);
                engine.SetObjectTransparency(entry.Main, 0);
            }
            else
            {
                engine.SetObjectDisplayMode(entry.Main, OcctDisplayMode.Shaded);
                engine.SetObjectTransparency(entry.Main, _visualStyle == ViewportVisualStyle.Transparent ? 0.62 : 0);
            }

            bool edgesVisible = commandVisible && _visualStyle == ViewportVisualStyle.ShadedWithEdges;
            foreach (OcctShape edge in entry.Edges)
                engine.SetObjectVisible(edge, edgesVisible);
        }

        private bool IsCommandVisible(OcctPreviewItem item)
        {
            if (_hiddenCommandIds.Contains(item.CommandId) || _hiddenCommandIds.Contains(item.BranchId))
                return false;
            return string.IsNullOrWhiteSpace(_isolatedCommandId)
                || MatchesCommandOrBranch(item, _isolatedCommandId);
        }

        private static bool MatchesCommandOrBranch(OcctPreviewItem item, string id) =>
            item != null && (string.Equals(item.CommandId, id, StringComparison.OrdinalIgnoreCase)
                          || string.Equals(item.BranchId, id, StringComparison.OrdinalIgnoreCase));

        private void ConfigureMainObject(OcctEngine engine, OcctShape main, OcctPreviewItem item, bool forceShaded = false)
        {
            int sameCommandCount = _pendingItems.Count(x => string.Equals(x.CommandId, item.CommandId, StringComparison.OrdinalIgnoreCase));
            string partName = sameCommandCount > 1 ? $"{item.Name} [{item.Index}]" : item.Name;
            engine.SetObjectName(main, partName);
            engine.SetApplicationTag(main, "modelscript:" + item.CommandId + ":" + item.Index.ToString(CultureInfo.InvariantCulture));
            engine.SetObjectColor(main, ParseColor(item.Color));
            engine.SetObjectDisplayMode(main, forceShaded ? OcctDisplayMode.Shaded : (_visualStyle == ViewportVisualStyle.Wireframe ? OcctDisplayMode.Wireframe : OcctDisplayMode.Shaded));
            if (forceShaded)
                engine.SetObjectTransparency(main, 0);
        }

        private static OcctShape CreateViewerShape(OcctEngine engine, OcctPreviewItem item)
        {
            if (item?.SourceModel == null || !item.Shape.IsValid)
                throw new InvalidOperationException(LanguageManager.Instance.GetString("Runtime_NoOutputGeometry"));

            OcctShape viewerShape = engine.MakeVertex(OcctPoint3d.Origin);
            engine.UpdateShape(viewerShape, item.SourceModel, item.Shape);
            return viewerShape;
        }

        private static OcctPreviewItem[] NormalizeItems(IReadOnlyList<OcctPreviewItem> items) =>
            items?.Where(x => x != null && x.SourceModel != null && x.Shape.IsValid && !string.IsNullOrWhiteSpace(x.SceneKey)).ToArray()
            ?? Array.Empty<OcctPreviewItem>();

        private static Color ParseColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return Color.FromArgb(217, 226, 236);
            string text = value.Trim();
            if (text.Length == 7 && text[0] == '#' && int.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
                return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
            return Color.FromArgb(217, 226, 236);
        }
    }
}
