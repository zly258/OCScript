using ModelScript.Localization;
using ModelScript.Scripting.Common;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    public abstract class EdgeFeatureTransformCommand : BaseTransformCommand
    {
        protected EdgeFeatureTransformCommand()
        {
            AllEdges = true;
            EdgeReferences = new List<EdgeTopologyReference>();
        }

        [LocalizedDisplayName("DisplayName_AllEdges"), LocalizedCategory("Category_EdgeFeature")]
        [PropertyGridOrder(100)]
        public bool AllEdges { get; set; }

        [Browsable(false)]
        public List<EdgeTopologyReference> EdgeReferences { get; set; }

        [LocalizedDisplayName("DisplayName_SelectedEdgeCount"), LocalizedCategory("Category_EdgeFeature")]
        [PropertyGridOrder(110)]
        [ReadOnly(true)]
        public int SelectedEdgeCount => AllEdges ? 0 : EdgeReferences?.Count ?? 0;

        [LocalizedDisplayName("DisplayName_SelectionSummary"), LocalizedCategory("Category_EdgeFeature")]
        [PropertyGridOrder(115)]
        [ReadOnly(true)]
        public string SelectionSummary => AllEdges
            ? LanguageManager.Instance.GetString("DisplayName_AllEdges")
            : ((EdgeReferences?.Count ?? 0) > 0
                ? $"{EdgeReferences.Count}"
                : LanguageManager.Instance.GetString("DisplayName_NoEdgesSelected"));
    }
}
