using System.ComponentModel;

namespace ModelScript.Scripting.Enums
{
    /// <summary>Parameter value type.</summary>
    public enum ParameterTypeEnum
    {
        [Description("Description_Double")]
        Double,

        [Description("Description_Integer")]
        Integer,

        [Description("Description_Degree")]
        Degree,

        [Description("Description_String")]
        String,

        [Description("Description_Boolean")]
        Boolean
    }
}
