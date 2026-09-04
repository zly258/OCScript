using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_BoxSolidCommand")]
    public sealed class BoxSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Length"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(100)]
        public string Length { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Width"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(110)]
        public string Width { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Height"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(120)]
        public string Height { get; set; }
    }
}
