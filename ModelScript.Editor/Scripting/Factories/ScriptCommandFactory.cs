using ModelScript.Localization;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Scripting.Factories
{
    /// <summary>
    /// Stable registry for the public ModelScript format. Persisted ids, construction and presentation
    /// metadata come only from SupportedCommandCatalog and are independent from CLR naming conventions.
    /// </summary>
    public static class ScriptCommandFactory
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        private static readonly Lazy<Dictionary<string, ScriptTypeRegistration<BaseCommand>>> CommandsById =
            new(() => CreateIdMap(SupportedCommandCatalog.CommandRegistrations));

        private static readonly Lazy<Dictionary<Type, ScriptTypeRegistration<BaseCommand>>> CommandsByType =
            new(() => CreateTypeMap(SupportedCommandCatalog.CommandRegistrations));

        private static readonly Lazy<Dictionary<string, ScriptTypeRegistration<BaseTransformCommand>>> TransformsById =
            new(() => CreateIdMap(SupportedCommandCatalog.TransformRegistrations));

        private static readonly Lazy<Dictionary<Type, ScriptTypeRegistration<BaseTransformCommand>>> TransformsByType =
            new(() => CreateTypeMap(SupportedCommandCatalog.TransformRegistrations));

        public static BaseCommand CreateCommand(string typeId)
        {
            if (string.IsNullOrWhiteSpace(typeId) ||
                !CommandsById.Value.TryGetValue(typeId.Trim(), out ScriptTypeRegistration<BaseCommand> registration))
                return null;
            return registration.Create();
        }

        public static BaseTransformCommand CreateTransform(string typeId)
        {
            if (string.IsNullOrWhiteSpace(typeId) ||
                !TransformsById.Value.TryGetValue(typeId.Trim(), out ScriptTypeRegistration<BaseTransformCommand> registration))
                return null;
            return registration.Create();
        }

        public static string GetCommandTypeId(Type type)
        {
            if (type == null || !CommandsByType.Value.TryGetValue(type, out ScriptTypeRegistration<BaseCommand> registration))
                throw new InvalidOperationException(T("Factory_CommandTypeNotRegistered", type?.FullName ?? "<null>"));
            return registration.TypeId;
        }

        public static string GetTransformTypeId(Type type)
        {
            if (type == null || !TransformsByType.Value.TryGetValue(type, out ScriptTypeRegistration<BaseTransformCommand> registration))
                throw new InvalidOperationException(T("Factory_TransformTypeNotRegistered", type?.FullName ?? "<null>"));
            return registration.TypeId;
        }

        public static T CreateCommand<T>() where T : BaseCommand => CreateCommand(typeof(T)) as T;

        public static BaseCommand CreateCommand(Type type) =>
            type != null && CommandsByType.Value.TryGetValue(type, out ScriptTypeRegistration<BaseCommand> registration)
                ? registration.Create()
                : null;

        public static T CreateTransform<T>() where T : BaseTransformCommand => CreateTransform(typeof(T)) as T;

        public static BaseTransformCommand CreateTransform(Type type) =>
            type != null && TransformsByType.Value.TryGetValue(type, out ScriptTypeRegistration<BaseTransformCommand> registration)
                ? registration.Create()
                : null;

        public static CommandDescriptor GetCommandDescriptor(Type type) =>
            type != null && CommandsByType.Value.TryGetValue(type, out ScriptTypeRegistration<BaseCommand> registration)
                ? BuildDescriptor(registration)
                : null;

        public static CommandDescriptor GetTransformDescriptor(Type type) =>
            type != null && TransformsByType.Value.TryGetValue(type, out ScriptTypeRegistration<BaseTransformCommand> registration)
                ? BuildDescriptor(registration)
                : null;

        public static IReadOnlyList<CommandDescriptor> GetCommandDescriptors() =>
            BuildDescriptors(SupportedCommandCatalog.CommandRegistrations);

        public static IReadOnlyList<CommandDescriptor> GetTransformDescriptors() =>
            BuildDescriptors(SupportedCommandCatalog.TransformRegistrations);

        private static Dictionary<string, ScriptTypeRegistration<TBase>> CreateIdMap<TBase>(
            IReadOnlyList<ScriptTypeRegistration<TBase>> registrations) where TBase : class
        {
            Dictionary<string, ScriptTypeRegistration<TBase>> result = new(StringComparer.Ordinal);
            foreach (ScriptTypeRegistration<TBase> registration in registrations ?? Array.Empty<ScriptTypeRegistration<TBase>>())
            {
                if (!result.TryAdd(registration.TypeId, registration))
                    throw new InvalidOperationException(T("Factory_DuplicateTypeId", registration.TypeId));
            }
            return result;
        }

        private static Dictionary<Type, ScriptTypeRegistration<TBase>> CreateTypeMap<TBase>(
            IReadOnlyList<ScriptTypeRegistration<TBase>> registrations) where TBase : class
        {
            Dictionary<Type, ScriptTypeRegistration<TBase>> result = new();
            foreach (ScriptTypeRegistration<TBase> registration in registrations ?? Array.Empty<ScriptTypeRegistration<TBase>>())
            {
                if (!result.TryAdd(registration.Type, registration))
                    throw new InvalidOperationException(T("Factory_CommandTypeNotRegistered", registration.Type.FullName));
            }
            return result;
        }

        private static IReadOnlyList<CommandDescriptor> BuildDescriptors<TBase>(
            IReadOnlyList<ScriptTypeRegistration<TBase>> registrations) where TBase : class
        {
            List<CommandDescriptor> descriptors = registrations
                .Select(x => BuildDescriptor(x))
                .ToList();
            descriptors.Sort(CompareDescriptors);
            return descriptors;
        }

        private static CommandDescriptor BuildDescriptor<TBase>(ScriptTypeRegistration<TBase> registration) where TBase : class =>
            new(
                registration.Type,
                registration.TypeId,
                registration.Category,
                registration.DisplayNameKey,
                registration.IconKey,
                registration.Order);

        private static int CompareDescriptors(CommandDescriptor left, CommandDescriptor right)
        {
            int byCategory = left.Category.CompareTo(right.Category);
            if (byCategory != 0) return byCategory;

            int byOrder = left.Order.CompareTo(right.Order);
            if (byOrder != 0) return byOrder;

            return string.Compare(left.TypeId, right.TypeId, StringComparison.Ordinal);
        }
    }
}
