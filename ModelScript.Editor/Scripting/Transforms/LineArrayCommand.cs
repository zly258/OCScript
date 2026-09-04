using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Performs a linear array along a 3D vector.</summary>
    public sealed class LineArrayCommand : ArrayCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_DirectionX"), LocalizedCategory("Category_Array")]
        public string VecX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_DirectionY"), LocalizedCategory("Category_Array")]
        public string VecY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_DirectionZ"), LocalizedCategory("Category_Array")]
        public string VecZ { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [NumericValueConstraint(1, IntegerOnly = true)]
        [LocalizedDisplayName("DisplayName_Count"), LocalizedCategory("Category_Array")]
        public string ArrayNumber { get; set; }
    }
}
