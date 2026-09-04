using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Rotates the parent command result around the base point's world X/Y/Z axes in sequence.</summary>
    public sealed class RotateCommand : BaseTransformCommand
    {
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_BaseX"), LocalizedCategory("Category_RotateBase")]
        public string BaseX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_BaseY"), LocalizedCategory("Category_RotateBase")]
        public string BaseY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_BaseZ"), LocalizedCategory("Category_RotateBase")]
        public string BaseZ { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RotateAngleX"), LocalizedCategory("Category_RotateAngle")]
        public string VecX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RotateAngleY"), LocalizedCategory("Category_RotateAngle")]
        public string VecY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RotateAngleZ"), LocalizedCategory("Category_RotateAngle")]
        public string VecZ { get; set; }
    }
}
