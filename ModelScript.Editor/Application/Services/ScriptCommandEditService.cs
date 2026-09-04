using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>Pure document editing operations. Referential integrity is checked before destructive edits.</summary>
    public sealed class ScriptCommandEditService
    {
        private readonly Action<ScriptInfo> _normalize = ScriptModelContextService.Normalize;
        private readonly Action<BaseCommand, BaseTransformCommand, BaseTransformCommand> _moveTransform =
            static (command, source, target) => MoveItem(command?.Transforms, source, target);

        public void AddParameter(ScriptInfo script, ScriptParameterInfo parameter)
        {
            if (script == null || parameter == null) return;
            _normalize(script);
            script.ScriptParameterInfos.Add(parameter);
            _normalize(script);
        }

        public void RemoveParameter(ScriptInfo script, ScriptParameterInfo parameter)
        {
            if (script == null) return;
            script.ScriptParameterInfos?.Remove(parameter);
            _normalize(script);
        }

        public void AddExpression(ScriptInfo script, ScriptExpressionInfo expression)
        {
            if (script == null || expression == null) return;
            _normalize(script);
            script.ScriptExpressions.Add(expression);
            _normalize(script);
        }

        public void RemoveExpression(ScriptInfo script, ScriptExpressionInfo expression)
        {
            if (script == null) return;
            script.ScriptExpressions?.Remove(expression);
            _normalize(script);
        }

        public void AddCommand(ScriptInfo script, BaseCommand command)
        {
            if (script == null || command == null) return;
            _normalize(script);
            _ = command.Id;
            command.Transforms ??= new List<BaseTransformCommand>();
            script.InputCommands.Add(command);
            _normalize(script);
        }

        public void RemoveCommand(ScriptInfo script, BaseCommand command)
        {
            if (script == null || command == null) return;
            script.InputCommands?.Remove(command);
            _normalize(script);
        }

        public void AddTransform(ScriptInfo script, BaseCommand command, BaseTransformCommand transform)
        {
            if (script == null || command == null || transform == null) return;
            _normalize(script);
            command.Transforms ??= new List<BaseTransformCommand>();
            command.Transforms.Add(transform);
            _normalize(script);
        }

        public void RemoveTransform(ScriptInfo script, BaseCommand command, BaseTransformCommand transform)
        {
            if (script == null) return;
            command?.Transforms?.Remove(transform);
            _normalize(script);
        }

        public void MoveParameter(ScriptInfo script, ScriptParameterInfo source, ScriptParameterInfo target)
        {
            if (script == null) return;
            MoveItem(script.ScriptParameterInfos, source, target);
            _normalize(script);
        }

        public void MoveCommand(ScriptInfo script, BaseCommand source, BaseCommand target)
        {
            if (script == null) return;
            MoveItem(script.InputCommands, source, target);
            _normalize(script);
        }

        public void MoveTransform(BaseCommand command, BaseTransformCommand source, BaseTransformCommand target) =>
            _moveTransform(command, source, target);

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
