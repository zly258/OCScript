using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Translates the parent command result.</summary>
    public sealed class MoveCommand : BaseTransformCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MoveX"), LocalizedCategory("Category_Move")]
        public string VecX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MoveY"), LocalizedCategory("Category_Move")]
        public string VecY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_MoveZ"), LocalizedCategory("Category_Move")]
        public string VecZ { get; set; }
    }
}
