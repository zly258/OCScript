using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Profiles
{
    /// <summary>2D regular polygon: center, circumradius and side count.</summary>
    [LocalizedDescription("Description_RegularPolygonShapeCommand")]
    public sealed class RegularPolygonShapeCommand : ShapeCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterX"), LocalizedCategory("Category_RegularPolygon")]
        [PropertyGridOrder(100)]
        public string CenterX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterY"), LocalizedCategory("Category_RegularPolygon")]
        [PropertyGridOrder(110)]
        public string CenterY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Radius"), LocalizedCategory("Category_RegularPolygon")]
        [PropertyGridOrder(120)]
        public string Radius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [NumericValueConstraint(3, IntegerOnly = true)]
        [LocalizedDisplayName("DisplayName_SideCount"), LocalizedCategory("Category_RegularPolygon")]
        [PropertyGridOrder(130)]
        public string SideCount { get; set; }
    }
}
