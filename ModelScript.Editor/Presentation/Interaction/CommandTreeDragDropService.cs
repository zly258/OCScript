using ModelScript.Application.Services;
using ModelScript.Models.Results;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using ModelScript.Localization;
using System.Windows.Controls;

namespace ModelScript.Presentation.Interaction
{
    /// <summary>Model tree reorder service. Transforms may only move inside the same owning command.</summary>
    public sealed class CommandTreeDragDropService
    {
        private readonly LanguageManager _languageManager = LanguageManager.Instance;

        private string T(string key, params object[] args) => _languageManager.GetString(key, args);

        public CommandDragDropResult ValidateMove(TreeViewItem sourceItem, TreeViewItem targetItem, TreeViewItem parameterRootNode)
        {
            if (sourceItem == null) return CommandDragDropResult.Fail(T("Drag_SourceRequired"));
            if (targetItem == null) return CommandDragDropResult.Fail(T("Drag_TargetRequired"));
            if (sourceItem == targetItem) return CommandDragDropResult.Fail(T("Drag_SameNode"));
            if (sourceItem.Tag is BaseCommand)
                return targetItem.Tag is BaseCommand ? CommandDragDropResult.Ok(T("Drag_CommandMoved")) : CommandDragDropResult.Fail(T("Drag_CommandScope"));
            if (sourceItem.Tag is BaseTransformCommand)
            {
                bool sameOwner = sourceItem.Parent is TreeViewItem sourceParent && targetItem.Parent is TreeViewItem targetParent
                    && ReferenceEquals(sourceParent, targetParent) && sourceParent.Tag is BaseCommand;
                return targetItem.Tag is BaseTransformCommand && sameOwner
                    ? CommandDragDropResult.Ok(T("Drag_TransformMoved"))
                    : CommandDragDropResult.Fail(T("Drag_TransformScope"));
            }
            if (sourceItem.Tag is ScriptParameterInfo)
                return targetItem.Tag is ScriptParameterInfo || targetItem == parameterRootNode ? CommandDragDropResult.Ok(T("Drag_ParameterMoved")) : CommandDragDropResult.Fail(T("Drag_ParameterScope"));
            return CommandDragDropResult.Fail(T("Drag_Unsupported"));
        }

        public CommandDragDropResult Drop(TreeViewItem sourceItem, TreeViewItem targetItem, ScriptInfo scriptInfo, TreeViewItem parameterRootNode, ScriptCommandEditService editService)
        {
            CommandDragDropResult valid = ValidateMove(sourceItem, targetItem, parameterRootNode);
            if (!valid.Success) return valid;
            if (scriptInfo == null || editService == null) return CommandDragDropResult.Fail(T("Drag_ContextUnavailable"));
            if (sourceItem.Tag is ScriptParameterInfo sourceParameter)
            {
                if (targetItem.Tag is ScriptParameterInfo targetParameter)
                {
                    editService.MoveParameter(scriptInfo, sourceParameter, targetParameter);
                }
                else
                {
                    scriptInfo.ScriptParameterInfos.Remove(sourceParameter);
                    scriptInfo.ScriptParameterInfos.Add(sourceParameter);
                    ScriptModelContextService.Normalize(scriptInfo);
                }
                return CommandDragDropResult.Ok(T("Drag_ParameterMoved"));
            }
            if (sourceItem.Tag is BaseCommand sourceCommand && targetItem.Tag is BaseCommand targetCommand)
            {
                editService.MoveCommand(scriptInfo, sourceCommand, targetCommand);
                return CommandDragDropResult.Ok(T("Drag_CommandMoved"));
            }
            if (sourceItem.Tag is BaseTransformCommand sourceTransform && targetItem.Tag is BaseTransformCommand targetTransform
                && sourceItem.Parent is TreeViewItem parent && parent.Tag is BaseCommand owner)
            {
                editService.MoveTransform(owner, sourceTransform, targetTransform);
                return CommandDragDropResult.Ok(T("Drag_TransformMoved"));
            }
            return CommandDragDropResult.Fail(T("Drag_Unsupported"));
        }
    }
}
