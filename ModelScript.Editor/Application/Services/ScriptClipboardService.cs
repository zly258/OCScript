namespace ModelScript.Application.Services
{
    /// <summary>
    /// In-editor clipboard.
    /// Holds in-process copies only; pasting produces independent copies via the script object Clone service.
    /// </summary>
    public sealed class ScriptClipboardService
    {
        private readonly ScriptObjectCloneService _cloneService;
        private object _value;

        public ScriptClipboardService()
            : this(new ScriptObjectCloneService())
        {
        }

        public ScriptClipboardService(ScriptObjectCloneService cloneService)
        {
            _cloneService = cloneService ?? new ScriptObjectCloneService();
        }

        public bool HasValue
        {
            get { return _value != null; }
        }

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
            T source = _value as T;
            return _cloneService.Clone(source);
        }

        public bool Is<T>() where T : class
        {
            return _value is T;
        }
    }
}

