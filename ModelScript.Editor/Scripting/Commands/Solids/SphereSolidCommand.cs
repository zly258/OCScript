using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_SphereSolidCommand")]
    public sealed class SphereSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Radius"), LocalizedCategory("Category_Sphere")]
        [PropertyGridOrder(100)]
        public string Radius { get; set; }
    }
}
