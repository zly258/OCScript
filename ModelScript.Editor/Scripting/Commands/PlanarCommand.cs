using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Enums;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands
{
    /// <summary>
    /// Base class for 2D modeling commands. Local points store only X/Y; Plane decides the world-coordinate mapping.
    /// </summary>
    public abstract class PlanarCommand : BaseCommand
    {
        protected PlanarCommand()
        {
            Plane = SketchPlaneEnum.XOY;
        }

        [LocalizedDisplayName("DisplayName_Plane"), LocalizedCategory("Category_Placement")]
        [TypeConverter(typeof(EnumTypeConverter))]
        [PropertyGridOrder(40)]
        public SketchPlaneEnum Plane { get; set; }
    }
}
