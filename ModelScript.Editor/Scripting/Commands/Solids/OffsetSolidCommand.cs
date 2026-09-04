using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_OffsetSolidCommand")]
    public sealed class OffsetSolidCommand : SolidCommand
    {
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_TargetId"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(100)]
        public string TargetId { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Offset"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(110)]
        public string Offset { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Tolerance"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(120)]
        public string Tolerance { get; set; }
    }
}
