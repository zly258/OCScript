using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Profiles
{
    [LocalizedDescription("Description_EllipseShapeCommand")]
    public sealed class EllipseShapeCommand : ShapeCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterX"), LocalizedCategory("Category_Ellipse")]
        [PropertyGridOrder(100)]
        public string CenterX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterY"), LocalizedCategory("Category_Ellipse")]
        [PropertyGridOrder(110)]
        public string CenterY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MajorRadius"), LocalizedCategory("Category_Ellipse")]
        [PropertyGridOrder(120)]
        public string MajorRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MinorRadius"), LocalizedCategory("Category_Ellipse")]
        [PropertyGridOrder(130)]
        public string MinorRadius { get; set; }
    }
}
