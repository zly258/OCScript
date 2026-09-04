using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Curves
{
    /// <summary>Arc: center + radius + start/end angle.</summary>
    [LocalizedDescription("Description_ArcLineCommand")]
    public sealed class ArcLineCommand : LineCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterX"), LocalizedCategory("Category_ArcLine")]
        [PropertyGridOrder(100)]
        public string CenterX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterY"), LocalizedCategory("Category_ArcLine")]
        [PropertyGridOrder(110)]
        public string CenterY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Radius"), LocalizedCategory("Category_ArcLine")]
        [PropertyGridOrder(120)]
        public string Radius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_StartAngle"), LocalizedCategory("Category_ArcLine")]
        [PropertyGridOrder(130)]
        public string StartAngle { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_EndAngle"), LocalizedCategory("Category_ArcLine")]
        [PropertyGridOrder(140)]
        public string EndAngle { get; set; }
    }
}
