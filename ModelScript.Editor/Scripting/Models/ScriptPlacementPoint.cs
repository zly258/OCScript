using ModelScript.Scripting.Common;
using System.ComponentModel;
using ModelScript.Localization;

namespace ModelScript.Scripting.Models
{
    /// <summary>
    /// Model placement anchor point.
    /// </summary>
    public class ScriptPlacementPoint
    {
        public ScriptPlacementPoint()
        {
            Point = new PointString();
        }

        [Browsable(false)]
        public string Name { get; set; }

        [LocalizedDisplayName("DisplayName_Point"), LocalizedCategory("Category_PlacementPoint")]
        public PointString Point { get; set; }
    }
}
