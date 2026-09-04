using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Scripting.Transforms;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Performs deep copies using the current JSON model format, ensuring editor copy/paste and persistence share the same data contract.
    /// </summary>
    public static class ScriptObjectCloneService
    {
        public static ScriptInfo CloneScript(ScriptInfo source)
        {
            ScriptInfo clone = ScriptJsonSerializer.CloneScript(source);
            ScriptModelContextService.Normalize(clone);
            return clone;
        }

        public static ScriptParameterInfo CloneParameter(ScriptParameterInfo source) => ScriptJsonSerializer.CloneParameter(source);

        public static ScriptExpressionInfo CloneExpression(ScriptExpressionInfo source) => ScriptJsonSerializer.CloneExpression(source);

        public static BaseCommand CloneCommand(BaseCommand source) => ScriptJsonSerializer.CloneCommand(source);

        public static BaseTransformCommand CloneTransform(BaseTransformCommand source) => ScriptJsonSerializer.CloneTransform(source);

        public static T Clone<T>(T source) where T : class
        {
            return source switch
            {
                ScriptInfo script => CloneScript(script) as T,
                ScriptParameterInfo parameter => CloneParameter(parameter) as T,
                ScriptExpressionInfo expression => CloneExpression(expression) as T,
                BaseCommand command => CloneCommand(command) as T,
                BaseTransformCommand transform => CloneTransform(transform) as T,
                _ => null
            };
        }
    }
}
