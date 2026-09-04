using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    public sealed class ChamferCommand : EdgeFeatureTransformCommand
    {
        public ChamferCommand() => Distance = "5";

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_ChamferDistance"), LocalizedCategory("Category_EdgeFeature")]
        [PropertyGridOrder(120)]
        public string Distance { get; set; }
    }
}
