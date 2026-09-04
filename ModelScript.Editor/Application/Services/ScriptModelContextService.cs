using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Runtime;
using ModelScript.Scripting.Transforms;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>Attaches document runtime context explicitly; persistence remains independent from this state.</summary>
    public static class ScriptModelContextService
    {
        public static void Normalize(ScriptInfo script)
        {
            if (script == null) return;

            script.ScriptParameterInfos ??= new List<ScriptParameterInfo>();
            script.ScriptExpressions ??= new List<ScriptExpressionInfo>();
            script.InputCommands ??= new List<BaseCommand>();
            script.PlacementPoints ??= new List<ScriptPlacementPoint>();

            foreach (ScriptParameterInfo parameter in script.ScriptParameterInfos)
                AttachValueScope(parameter, script);

            foreach (ScriptExpressionInfo expression in script.ScriptExpressions)
                AttachValueScope(expression, script);

            foreach (BaseCommand command in script.InputCommands)
                AttachCommandContext(script, command);

            foreach (ScriptPlacementPoint placementPoint in script.PlacementPoints)
                AttachValueScope(placementPoint?.Point, script);
        }

        public static void AttachCommandContext(ScriptInfo script, BaseCommand command)
        {
            if (script == null || command == null) return;

            _ = command.Id;
            command.InputCommands = script.InputCommands;
            command.Transforms ??= new List<BaseTransformCommand>();
            AttachValueScope(command, script);
            AttachNestedValueScopes(command, script);

            foreach (BaseTransformCommand transform in command.Transforms)
                AttachTransformContext(script, transform);
        }

        public static void AttachTransformContext(ScriptInfo script, BaseTransformCommand transform)
        {
            if (script == null || transform == null) return;

            transform.InputCommands = script.InputCommands;
            AttachValueScope(transform, script);
            AttachNestedValueScopes(transform, script);
        }

        private static void AttachNestedValueScopes(object instance, ScriptInfo script)
        {
            if (instance is not IScriptNestedValueScopeProvider provider) return;
            foreach (IScriptRuntimeValueScope scope in provider.GetNestedValueScopes())
                AttachValueScope(scope, script);
        }

        private static void AttachValueScope(IScriptRuntimeValueScope scope, ScriptInfo script)
        {
            if (scope == null || script == null) return;
            scope.ScriptId = script.Id;
            scope.RuntimeScriptParameterInfos = script.ScriptParameterInfos;
            scope.RuntimeScriptExpressionInfos = script.ScriptExpressions;
        }
    }
}
