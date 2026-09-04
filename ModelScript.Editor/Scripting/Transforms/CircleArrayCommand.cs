using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Enums;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Performs a circular array around a standard axis.</summary>
    public sealed class CircleArrayCommand : ArrayCommand
    {
        public CircleArrayCommand()
        {
            Axis = AxisDirectionEnum.Z;
        }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginX"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(100)]
        public string OriginX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginY"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(110)]
        public string OriginY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_OriginZ"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(120)]
        public string OriginZ { get; set; }

        [TypeConverter(typeof(EnumTypeConverter))]
        [LocalizedDisplayName("DisplayName_ArrayAxis"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(130)]
        public AxisDirectionEnum Axis { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ArrayAngle"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(140)]
        public string Angle { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [NumericValueConstraint(1, IntegerOnly = true)]
        [LocalizedDisplayName("DisplayName_ArrayNumber"), LocalizedCategory("Category_Array")]
        [PropertyGridOrder(150)]
        public string ArrayNumber { get; set; }
    }
}
