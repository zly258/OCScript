using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Scales the parent command result around a world-coordinate center.</summary>
    public sealed class ScaleCommand : BaseTransformCommand
    {
        public ScaleCommand()
        {
            CenterX = "0";
            CenterY = "0";
            CenterZ = "0";
            FactorX = "1";
            FactorY = "1";
            FactorZ = "1";
        }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ScaleCenterX"), LocalizedCategory("Category_ScaleCenter")]
        public string CenterX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ScaleCenterY"), LocalizedCategory("Category_ScaleCenter")]
        public string CenterY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ScaleCenterZ"), LocalizedCategory("Category_ScaleCenter")]
        public string CenterZ { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ScaleFactorX"), LocalizedCategory("Category_ScaleFactor")]
        public string FactorX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ScaleFactorY"), LocalizedCategory("Category_ScaleFactor")]
        public string FactorY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ScaleFactorZ"), LocalizedCategory("Category_ScaleFactor")]
        public string FactorZ { get; set; }
    }
}
