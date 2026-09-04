using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_WedgeSolidCommand")]
    public sealed class WedgeSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Dx"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(100)]
        public string Dx { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Dy"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(110)]
        public string Dy { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Dz"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(120)]
        public string Dz { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Ltx"), LocalizedCategory("Category_Solid")]
        [PropertyGridOrder(130)]
        public string Ltx { get; set; }
    }
}
