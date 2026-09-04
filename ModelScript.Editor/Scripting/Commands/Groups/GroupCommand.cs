using ModelScript.Presentation.Converters;
using ModelScript.Localization;
using ModelScript.Scripting.Common;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Groups
{
    /// <summary>Logical group that references multiple commands. The group stores command Ids rather than names.</summary>
    [LocalizedDescription("Description_GroupCommand")]
    public sealed class GroupCommand : BaseCommand
    {
        public GroupCommand() => CommandIds = new List<string>();

        [LocalizedDisplayName("DisplayName_GroupMembers"), LocalizedCategory("Category_Group")]
        [Editor(typeof(ModelScript.Presentation.PropertyGrid.Editors.CommandReferenceCollectionPropertyEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [PropertyGridOrder(100)]
        public List<string> CommandIds { get; set; }

        public override IEnumerable<string> ReferencedCommandIds => CommandIds ?? new List<string>();
    }
}
