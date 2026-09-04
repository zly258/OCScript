using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Curves
{
    [LocalizedDescription("Description_PointCommand")]
    public sealed class PointCommand : PlanarCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CoordinateX"), LocalizedCategory("Category_Point")]
        [PropertyGridOrder(100)]
        public string X { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_CoordinateY"), LocalizedCategory("Category_Point")]
        [PropertyGridOrder(110)]
        public string Y { get; set; }
    }
}
