using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Transforms
{
    public sealed class FilletCommand : EdgeFeatureTransformCommand
    {
        public FilletCommand() => Radius = "5";

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_FilletRadius"), LocalizedCategory("Category_EdgeFeature")]
        [PropertyGridOrder(120)]
        public string Radius { get; set; }
    }
}
