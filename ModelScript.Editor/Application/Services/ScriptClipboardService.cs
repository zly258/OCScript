namespace ModelScript.Application.Services
{
    /// <summary>
    /// In-editor clipboard.
    /// Holds in-process copies only; pasting produces independent copies via the script object clone service.
    /// </summary>
    public sealed class ScriptClipboardService
    {
        private object _value;

        public bool HasValue => _value != null;

        public void Set(object value)
        {
            _value = value;
        }

        public T Get<T>() where T : class
        {
            return _value as T;
        }

        public T Clone<T>() where T : class
        {
            return ScriptObjectCloneService.Clone(_value as T);
        }

        public bool Is<T>() where T : class
        {
            return _value is T;
        }
    }
}
