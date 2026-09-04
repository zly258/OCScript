using ModelScript.Localization;
using ModelScript.Scripting.Models;
using System.ComponentModel;
using System.Linq;

namespace ModelScript.Presentation.Tree.Models
{
    /// <summary>
    /// Property object for the shape root node.
    /// Shows overall shape statistics when the "shape" root node is selected, preventing it from being mistaken for an empty node.
    /// </summary>
    public sealed class ScriptShapeRootInfo
    {
        public ScriptShapeRootInfo(ScriptInfo scriptInfo)
        {
            ScriptInfo = scriptInfo;
        }

        [Browsable(false)]
        public ScriptInfo ScriptInfo { get; private set; }

        [LocalizedDisplayName("DisplayName_ShapeCommandCount"), LocalizedCategory("Category_BasicInfo")]
        [ReadOnly(true)]
        public int ShapeCommandCount
        {
            get { return ScriptInfo == null || ScriptInfo.InputCommands == null ? 0 : ScriptInfo.InputCommands.Count; }
        }

        [LocalizedDisplayName("DisplayName_TransformCommandCount"), LocalizedCategory("Category_BasicInfo")]
        [ReadOnly(true)]
        public int TransformCommandCount
        {
            get
            {
                return ScriptInfo?.InputCommands?.Where(x => x != null).Sum(x => x.Transforms?.Count ?? 0) ?? 0;
            }
        }

        [LocalizedDisplayName("DisplayName_GroupCommandCount"), LocalizedCategory("Category_BasicInfo")]
        [ReadOnly(true)]
        public int GroupCommandCount
        {
            get
            {
                if (ScriptInfo == null || ScriptInfo.InputCommands == null)
                    return 0;

                return ScriptInfo.InputCommands.Count(x => x != null && x.GetType().Name == "GroupCommand");
            }
        }
    }
}
