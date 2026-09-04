using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_ConeSolidCommand")]
    public sealed class ConeSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_BaseRadius"), LocalizedCategory("Category_Cone")]
        [PropertyGridOrder(100)]
        public string BaseRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_TopRadius"), LocalizedCategory("Category_Cone")]
        [PropertyGridOrder(110)]
        public string TopRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Height"), LocalizedCategory("Category_Cone")]
        [PropertyGridOrder(120)]
        public string Height { get; set; }
    }
}
