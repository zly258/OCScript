using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Curves
{
    /// <summary>Elliptical arc: center + major/minor radii + start/end angle.</summary>
    [LocalizedDescription("Description_EllipseArcLineCommand")]
    public sealed class EllipseArcLineCommand : LineCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterX"), LocalizedCategory("Category_EllipseArc")]
        [PropertyGridOrder(100)]
        public string CenterX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterY"), LocalizedCategory("Category_EllipseArc")]
        [PropertyGridOrder(110)]
        public string CenterY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MajorRadius"), LocalizedCategory("Category_EllipseArc")]
        [PropertyGridOrder(120)]
        public string MajorRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MinorRadius"), LocalizedCategory("Category_EllipseArc")]
        [PropertyGridOrder(130)]
        public string MinorRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_StartAngle"), LocalizedCategory("Category_EllipseArc")]
        [PropertyGridOrder(140)]
        public string StartAngle { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_EndAngle"), LocalizedCategory("Category_EllipseArc")]
        [PropertyGridOrder(150)]
        public string EndAngle { get; set; }
    }
}
