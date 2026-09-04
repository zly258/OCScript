using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Profiles
{
    [LocalizedDescription("Description_RectangleShapeCommand")]
    public sealed class RectangleShapeCommand : ShapeCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginX"), LocalizedCategory("Category_Rectangle")]
        [PropertyGridOrder(100)]
        public string OriginX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginY"), LocalizedCategory("Category_Rectangle")]
        [PropertyGridOrder(110)]
        public string OriginY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Length"), LocalizedCategory("Category_Rectangle")]
        [PropertyGridOrder(120)]
        public string Length { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Width"), LocalizedCategory("Category_Rectangle")]
        [PropertyGridOrder(130)]
        public string Width { get; set; }
    }
}
