using System;

namespace ModelScript.Application.Runtime
{
    public sealed class CommandSceneSelectionChangedEventArgs : EventArgs
    {
        public CommandSceneSelectionChangedEventArgs(string commandId) => CommandId = commandId;
        public string CommandId { get; }
    }

    /// <summary>Optional scene-selection bridge used to synchronize the viewer and command tree.</summary>
    public interface ICommandSceneSelectionController
    {
        event EventHandler<CommandSceneSelectionChangedEventArgs> CommandSelectionChanged;
        bool SelectCommand(string commandId);
        void ClearCommandSelection();
    }
}
