using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Profiles
{
    [LocalizedDescription("Description_CircleShapeCommand")]
    public sealed class CircleShapeCommand : ShapeCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterX"), LocalizedCategory("Category_Circle")]
        [PropertyGridOrder(100)]
        public string CenterX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CenterY"), LocalizedCategory("Category_Circle")]
        [PropertyGridOrder(110)]
        public string CenterY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Radius"), LocalizedCategory("Category_Circle")]
        [PropertyGridOrder(120)]
        public string Radius { get; set; }
    }
}
