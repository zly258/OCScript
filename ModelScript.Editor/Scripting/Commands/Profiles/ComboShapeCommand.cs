using ModelScript.Presentation.Converters;
using ModelScript.Localization;
using ModelScript.Scripting.Common;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Profiles
{
    [LocalizedDescription("Description_ComboShapeCommand")]
    public sealed class ComboShapeCommand : ShapeCommand
    {
        public ComboShapeCommand() => LineIds = new List<string>();
        [Editor(typeof(ModelScript.Presentation.PropertyGrid.Editors.CommandReferenceCollectionPropertyEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_LineCollection"), LocalizedCategory("Category_LineToSurface")]
        [PropertyGridOrder(100)]
        public List<string> LineIds { get; set; }

        public override IEnumerable<string> ReferencedCommandIds => LineIds ?? new List<string>();
    }
}
