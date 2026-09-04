using System.ComponentModel;

namespace ModelScript.Scripting.Enums
{
    /// <summary>Boolean operation type.</summary>
    public enum BooleanTypeEnum
    {
        [Description("Description_BooleanSubtract")]
        Subtract,

        [Description("Description_BooleanUnion")]
        Union,

        [Description("Description_BooleanIntersect")]
        Intersect
    }
}
