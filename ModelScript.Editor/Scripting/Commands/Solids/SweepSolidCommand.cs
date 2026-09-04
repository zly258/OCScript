using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_SweepSolidCommand")]
    public sealed class SweepSolidCommand : SolidCommand
    {
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_SweepProfile"), LocalizedCategory("Category_Sweep")]
        [PropertyGridOrder(100)]
        public string ProfileId { get; set; }

        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_SweepPath"), LocalizedCategory("Category_Sweep")]
        [PropertyGridOrder(110)]
        public string PathId { get; set; }
    }
}
