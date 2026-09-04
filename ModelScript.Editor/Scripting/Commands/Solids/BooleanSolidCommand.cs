using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_BooleanSolidCommand")]
    public sealed class BooleanSolidCommand : SolidCommand
    {
        public BooleanSolidCommand() => ToolIds = new List<string>();

        [LocalizedDisplayName("DisplayName_BooleanType"), LocalizedCategory("Category_BooleanSolid")]
        [TypeConverter(typeof(EnumTypeConverter))]
        [PropertyGridOrder(100)]
        public BooleanTypeEnum BooleanType { get; set; }

        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_BooleanMainBody"), LocalizedCategory("Category_BooleanSolid")]
        [PropertyGridOrder(110)]
        public string TargetId { get; set; }
        [Editor(typeof(ModelScript.Presentation.PropertyGrid.Editors.CommandReferenceCollectionPropertyEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_BooleanParameter"), LocalizedCategory("Category_BooleanSolid")]
        [PropertyGridOrder(120)]
        public List<string> ToolIds { get; set; }

        public override IEnumerable<string> ReferencedCommandIds
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(TargetId))
                    yield return TargetId;

                foreach (string id in ToolIds ?? new List<string>())
                    if (!string.IsNullOrWhiteSpace(id))
                        yield return id;
            }
        }
    }
}
