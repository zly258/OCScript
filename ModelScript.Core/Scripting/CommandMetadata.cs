using System;

namespace ModelScript.Scripting
{
    /// <summary>Public command grouping used for catalog ordering and presentation metadata.</summary>
    public enum CommandCategory
    {
        Curve,
        Profile,
        Solid,
        Group,
        Steel,
        Transform,
        Other
    }

    /// <summary>
    /// Catalog descriptor containing the registered CLR type, stable persisted type ID,
    /// and framework-neutral presentation metadata.
    /// </summary>
    public sealed class CommandDescriptor
    {
        public CommandDescriptor(
            Type type,
            string typeId,
            CommandCategory category,
            string displayNameKey,
            string iconKey,
            int order)
        {
            Type = type ?? throw new ArgumentNullException(nameof(type));
            TypeId = typeId ?? throw new ArgumentNullException(nameof(typeId));
            Category = category;
            DisplayNameKey = displayNameKey ?? throw new ArgumentNullException(nameof(displayNameKey));
            IconKey = iconKey;
            Order = order;
        }

        public Type Type { get; }
        public string TypeId { get; }
        public CommandCategory Category { get; }
        public string DisplayNameKey { get; }
        public string IconKey { get; }
        public int Order { get; }
    }
}
