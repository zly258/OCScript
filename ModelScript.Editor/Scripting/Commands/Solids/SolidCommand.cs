using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    /// <summary>Common base class for 3D solid/feature commands. A feature command's position is determined by its input geometry and its own transforms.</summary>
    public abstract class SolidCommand : BaseCommand
    {
    }

    /// <summary>3D primitive solids that can be created directly. Only these commands expose the initial world origin X/Y/Z.</summary>
    public abstract class PrimitiveSolidCommand : SolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginX"), LocalizedCategory("Category_Placement")]
        [PropertyGridOrder(50)]
        public string OriginX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginY"), LocalizedCategory("Category_Placement")]
        [PropertyGridOrder(60)]
        public string OriginY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginZ"), LocalizedCategory("Category_Placement")]
        [PropertyGridOrder(70)]
        public string OriginZ { get; set; }
    }
}
