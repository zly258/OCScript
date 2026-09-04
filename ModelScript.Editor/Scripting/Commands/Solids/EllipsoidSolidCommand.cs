using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_EllipsoidSolidCommand")]
    public sealed class EllipsoidSolidCommand : PrimitiveSolidCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RadiusX"), LocalizedCategory("Category_Ellipsoid")]
        [PropertyGridOrder(100)]
        public string RadiusX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RadiusY"), LocalizedCategory("Category_Ellipsoid")]
        [PropertyGridOrder(110)]
        public string RadiusY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RadiusZ"), LocalizedCategory("Category_Ellipsoid")]
        [PropertyGridOrder(120)]
        public string RadiusZ { get; set; }
    }
}
