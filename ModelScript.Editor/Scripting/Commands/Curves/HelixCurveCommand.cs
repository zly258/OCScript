using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Curves
{
    [LocalizedDescription("Description_HelixCurveCommand")]
    public sealed class HelixCurveCommand : BaseCommand, ICurveCommand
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

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Radius"), LocalizedCategory("Category_Curve")]
        [PropertyGridOrder(100)]
        public string Radius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Pitch"), LocalizedCategory("Category_Curve")]
        [PropertyGridOrder(110)]
        public string Pitch { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Turns"), LocalizedCategory("Category_Curve")]
        [PropertyGridOrder(120)]
        public string Turns { get; set; }
    }
}
