using ModelScript.Localization;
using ModelScript.Scripting.Common;
using ModelScript.Presentation.Converters;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands.Solids
{
    [LocalizedDescription("Description_ExtrudeSolidCommand")]
    public sealed class ExtrudeSolidCommand : SolidCommand
    {
        [TypeConverter(typeof(CommandReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_Face"), LocalizedCategory("Category_Extrude")]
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
        [LocalizedDisplayName("DisplayName_DirectionX"), LocalizedCategory("Category_Extrude")]
        [PropertyGridOrder(110)]
        public string VecX { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_DirectionY"), LocalizedCategory("Category_Extrude")]
        [PropertyGridOrder(120)]
        public string VecY { get; set; }

        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [LocalizedDisplayName("DisplayName_DirectionZ"), LocalizedCategory("Category_Extrude")]
        [PropertyGridOrder(130)]
        public string VecZ { get; set; }

        [TypeConverter(typeof(BooleanTypeConverter))]
        [LocalizedDisplayName("DisplayName_SmartSolid"), LocalizedCategory("Category_Extrude")]
        [PropertyGridOrder(140)]
        public bool IsSmartSolid { get; set; } = true;
    }
}
