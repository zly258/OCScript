using ModelScript.Presentation.Converters;
using ModelScript.Localization;
using ModelScript.Scripting.Common;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_LoftSolidCommand")]
    public sealed class LoftSolidCommand : SolidCommand
    {
        public LoftSolidCommand() => SectionIds = new List<string>();
        [Editor(typeof(ModelScript.Presentation.PropertyGrid.Editors.CommandReferenceCollectionPropertyEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Face"), LocalizedCategory("Category_Loft")]
        [PropertyGridOrder(100)]
        public List<string> SectionIds { get; set; }

        public override IEnumerable<string> ReferencedCommandIds => SectionIds ?? new List<string>();
    }
}
