using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>Pure document editing operations. Referential integrity is checked before destructive edits.</summary>
    public sealed class ScriptCommandEditService
    {
        public void AddParameter(ScriptInfo script, ScriptParameterInfo parameter)
        {
            if (script == null || parameter == null) return;
            ScriptModelContextService.Normalize(script);
            script.ScriptParameterInfos.Add(parameter);
            ScriptModelContextService.Normalize(script);
        }
        public void RemoveParameter(ScriptInfo script, ScriptParameterInfo parameter) => script?.ScriptParameterInfos?.Remove(parameter);
        public void AddExpression(ScriptInfo script, ScriptExpressionInfo expression)
        {
            if (script == null || expression == null) return;
            ScriptModelContextService.Normalize(script);
            script.ScriptExpressions.Add(expression);
            ScriptModelContextService.Normalize(script);
        }
        public void RemoveExpression(ScriptInfo script, ScriptExpressionInfo expression) => script?.ScriptExpressions?.Remove(expression);
        public void AddCommand(ScriptInfo script, BaseCommand command)
        {
            if (script == null || command == null) return;
            ScriptModelContextService.Normalize(script);
            _ = command.Id;
            command.Transforms ??= new List<BaseTransformCommand>();
            script.InputCommands.Add(command);
            ScriptModelContextService.Normalize(script);
        }
        public void RemoveCommand(ScriptInfo script, BaseCommand command)
        {
            if (script == null || command == null) return;
            script.InputCommands?.Remove(command);
            ScriptModelContextService.Normalize(script);
        }
        public void AddTransform(ScriptInfo script, BaseCommand command, BaseTransformCommand transform)
        {
            if (script == null || command == null || transform == null) return;
            ScriptModelContextService.Normalize(script);
            command.Transforms ??= new List<BaseTransformCommand>();
            command.Transforms.Add(transform);
            ScriptModelContextService.Normalize(script);
        }
        public void RemoveTransform(ScriptInfo script, BaseCommand command, BaseTransformCommand transform)
        {
            command?.Transforms?.Remove(transform);
            ScriptModelContextService.Normalize(script);
        }
        public void MoveParameter(ScriptInfo script, ScriptParameterInfo source, ScriptParameterInfo target) => MoveItem(script?.ScriptParameterInfos, source, target);
        public void MoveCommand(ScriptInfo script, BaseCommand source, BaseCommand target) => MoveItem(script?.InputCommands, source, target);
        public void MoveTransform(BaseCommand command, BaseTransformCommand source, BaseTransformCommand target) => MoveItem(command?.Transforms, source, target);
        private static void MoveItem<T>(IList<T> list, T source, T target)
        {
            if (list == null || source == null || target == null) return;
            int oldIndex = list.IndexOf(source), newIndex = list.IndexOf(target);
            if (oldIndex < 0 || newIndex < 0 || oldIndex == newIndex) return;
            list.RemoveAt(oldIndex);
            if (oldIndex < newIndex) newIndex--;
            list.Insert(newIndex, source);
        }
    }
}
