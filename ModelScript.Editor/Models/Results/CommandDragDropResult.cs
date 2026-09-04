namespace ModelScript.Models.Results
{
    /// <summary>
    /// Command tree drag-drop result, used to report a clear reason back to the UI.
    /// </summary>
    public sealed class CommandDragDropResult
    {
        private CommandDragDropResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }

        public bool Success { get; private set; }

        public string Message { get; private set; }

        public static CommandDragDropResult Ok(string message)
        {
            return new CommandDragDropResult(true, message);
        }

        public static CommandDragDropResult Fail(string message)
        {
            return new CommandDragDropResult(false, message);
        }
    }
}

