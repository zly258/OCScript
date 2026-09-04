using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_TubeSolidCommand")]
    public sealed class TubeSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OuterRadius"), LocalizedCategory("Category_Tube")]
        [PropertyGridOrder(100)]
        public string OuterRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_InnerRadius"), LocalizedCategory("Category_Tube")]
        [PropertyGridOrder(110)]
        public string InnerRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Height"), LocalizedCategory("Category_Tube")]
        [PropertyGridOrder(120)]
        public string Height { get; set; }
    }
}
