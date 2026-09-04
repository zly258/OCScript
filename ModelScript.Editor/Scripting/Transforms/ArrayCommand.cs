using ModelScript.Localization;

namespace ModelScript.Scripting.Transforms
{
    /// <summary>Common base for transforms embedded in array commands. The concrete type is uniquely determined by the runtime type and the JSON "type".</summary>
    public abstract class ArrayCommand : BaseTransformCommand
    {
    }
}
