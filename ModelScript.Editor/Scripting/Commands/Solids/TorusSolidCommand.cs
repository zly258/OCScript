using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_TorusSolidCommand")]
    public sealed class TorusSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MajorRadius"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(100)]
        public string MajorRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MinorRadius"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(110)]
        public string MinorRadius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_SweepAngle"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(120)]
        public string SweepAngle { get; set; }
    }
}
