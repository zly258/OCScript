using System;

namespace ModelScript.Scripting.Factories
{
    /// <summary>
    /// Explicit registration for one public script type. Persisted and presentation metadata are
    /// registered together and must not be derived from CLR type names or namespaces.
    /// </summary>
    public sealed class ScriptTypeRegistration<TBase> where TBase : class
    {
        private readonly Func<TBase> _factory;

        internal ScriptTypeRegistration(
            string typeId,
            Type type,
            Func<TBase> factory,
            CommandCategory category,
            string displayNameKey,
            string iconKey = null,
            int order = 0)
        {
            if (string.IsNullOrWhiteSpace(typeId))
                throw new ArgumentException("A script type id is required.", nameof(typeId));
            if (string.IsNullOrWhiteSpace(displayNameKey))
                throw new ArgumentException("A display-name resource key is required.", nameof(displayNameKey));

            Type = type ?? throw new ArgumentNullException(nameof(type));
            if (Type.IsAbstract || !typeof(TBase).IsAssignableFrom(Type))
                throw new ArgumentException($"Type '{Type.FullName}' is not a concrete {typeof(TBase).Name}.", nameof(type));

            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            TypeId = typeId;
            Category = category;
            DisplayNameKey = displayNameKey;
            IconKey = iconKey;
            Order = order;
        }

        public string TypeId { get; }
        public Type Type { get; }
        public CommandCategory Category { get; }
        public string DisplayNameKey { get; }
        public string IconKey { get; }
        public int Order { get; }

        public TBase Create() => _factory();
    }
}
