using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_RevolutionSolidCommand")]
    public sealed class RevolutionSolidCommand : SolidCommand
    {
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Face"), LocalizedCategory("Category_Revolution")]
        [PropertyGridOrder(100)]
        public string ProfileId { get; set; }

        public override IEnumerable<string> ReferencedCommandIds
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(ProfileId))
                    yield return ProfileId;
            }
        }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RotationAxisX"), LocalizedCategory("Category_Revolution")]
        [PropertyGridOrder(110)]
        public string AxisX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RotationAxisY"), LocalizedCategory("Category_Revolution")]
        [PropertyGridOrder(120)]
        public string AxisY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_RotationAxisZ"), LocalizedCategory("Category_Revolution")]
        [PropertyGridOrder(130)]
        public string AxisZ { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Sweep"), LocalizedCategory("Category_Revolution")]
        [PropertyGridOrder(140)]
        public string Sweep { get; set; }

        [TypeConverter(typeof(BooleanTypeConverter))]
        [LocalizedDisplayName("DisplayName_SmartSolid"), LocalizedCategory("Category_Revolution")]
        [PropertyGridOrder(150)]
        public bool IsSmartSolid { get; set; } = true;
    }
}
