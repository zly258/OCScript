using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_CylinderSolidCommand")]
    public sealed class CylinderSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Radius"), LocalizedCategory("Category_Cylinder")]
        [PropertyGridOrder(100)]
        public string Radius { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Height"), LocalizedCategory("Category_Cylinder")]
        [PropertyGridOrder(110)]
        public string Height { get; set; }
    }
}
