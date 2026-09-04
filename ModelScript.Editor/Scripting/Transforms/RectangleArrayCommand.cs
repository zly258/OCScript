using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Performs a rectangular array along the X/Y directions.</summary>
    public sealed class RectangleArrayCommand : ArrayCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_SpacingX"), LocalizedCategory("Category_Array")]
        public string ArraySpaceX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_SpacingY"), LocalizedCategory("Category_Array")]
        public string ArraySpaceY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [NumericValueConstraint(1, IntegerOnly = true)]
        [LocalizedDisplayName("DisplayName_CountX"), LocalizedCategory("Category_Array")]
        public string ArrayNumberX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [NumericValueConstraint(1, IntegerOnly = true)]
        [LocalizedDisplayName("DisplayName_CountY"), LocalizedCategory("Category_Array")]
        public string ArrayNumberY { get; set; }
    }
}
