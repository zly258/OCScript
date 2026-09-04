using ModelScript.Application.Services;
using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Presentation.PropertyGrid.Editors;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ModelScript.Presentation.PropertyGrid
{
    /// <summary>
    /// TypeDescriptionProvider for PropertyGrid ordering, editors, and live reference information.
    /// Reference information is derived at runtime and never persisted into the script schema.
    /// </summary>
    internal static class PropertyGridTypeDescriptionProvider
    {
        private static readonly HashSet<Type> RegisteredTypes = new();
        private static readonly ConditionalWeakTable<object, ScriptInfo> ScriptContexts = new();
        private static readonly object SyncRoot = new();

        public static void Prepare(object instance, ScriptInfo script)
        {
            if (instance == null)
                return;

            ScriptContexts.Remove(instance);
            if (script != null)
                ScriptContexts.Add(instance, script);

            RegisterType(instance.GetType());
            RegisterType(typeof(PointString));
            RegisterType(typeof(Point2String));
        }

        private static void RegisterType(Type type)
        {
            if (RegisteredTypes.Contains(type))
                return;

            lock (SyncRoot)
            {
                if (RegisteredTypes.Add(type))
                {
                    TypeDescriptor.AddProvider(new OrderedTypeDescriptionProvider(TypeDescriptor.GetProvider(type)), type);
                    TypeDescriptor.Refresh(type);
                }
            }
        }

        internal static IReadOnlyList<ScriptReferenceUsage> GetReferenceUsages(object instance)
        {
            if (instance == null || !ScriptContexts.TryGetValue(instance, out ScriptInfo script))
                return Array.Empty<ScriptReferenceUsage>();

            return instance switch
            {
                BaseCommand command => ScriptReferenceInspector.FindCommandReferences(script, command.Id),
                ScriptParameterInfo parameter => ScriptReferenceInspector.FindValueReferences(script, parameter.Name),
                ScriptExpressionInfo expression => ScriptReferenceInspector.FindValueReferences(script, expression.Name, expression),
                _ => Array.Empty<ScriptReferenceUsage>()
            };
        }

        private sealed class OrderedTypeDescriptionProvider : TypeDescriptionProvider
        {
            public OrderedTypeDescriptionProvider(TypeDescriptionProvider parent)
                : base(parent)
            {
            }

            public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance) =>
                new OrderedCustomTypeDescriptor(base.GetTypeDescriptor(objectType, instance), instance);
        }

        private sealed class OrderedCustomTypeDescriptor : CustomTypeDescriptor
        {
            private readonly object _instance;

            public OrderedCustomTypeDescriptor(ICustomTypeDescriptor parent, object instance)
                : base(parent)
            {
                _instance = instance;
            }

            public override PropertyDescriptorCollection GetProperties() => Wrap(base.GetProperties(), _instance);

            public override PropertyDescriptorCollection GetProperties(Attribute[] attributes) => Wrap(base.GetProperties(attributes), _instance);

            private static PropertyDescriptorCollection Wrap(PropertyDescriptorCollection properties, object instance)
            {
                if (properties == null)
                    return properties;

                List<PropertyDescriptor> list = properties
                    .Cast<PropertyDescriptor>()
                    .Select(p => (PropertyDescriptor)new OrderedPropertyDescriptor(p))
                    .ToList();

                if (instance is BaseCommand or ScriptParameterInfo or ScriptExpressionInfo)
                {
                    IReadOnlyList<ScriptReferenceUsage> usages = GetReferenceUsages(instance);
                    list.Add(new ReferenceCountPropertyDescriptor(instance.GetType(), 900));
                    for (int index = 0; index < usages.Count; index++)
                    {
                        list.Add(new ReferenceUsagePropertyDescriptor(
                            instance.GetType(),
                            $"ReferencedBy_{index + 1}",
                            usages[index],
                            index + 1,
                            910 + index));
                    }
                }

                list = list
                    .OrderBy(GetOrder)
                    .ThenBy(p => p.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                return new PropertyDescriptorCollection(list.ToArray(), true);
            }

            private static int GetOrder(PropertyDescriptor property) =>
                property.Attributes[typeof(PropertyGridOrderAttribute)] is PropertyGridOrderAttribute order
                    ? order.Order
                    : int.MaxValue;
        }

        private sealed class OrderedPropertyDescriptor : PropertyDescriptor
        {
            private static readonly ExpressionPropertyEditor ExpressionEditor = new();
            private readonly PropertyDescriptor _inner;

            public OrderedPropertyDescriptor(PropertyDescriptor inner)
                : base(inner)
            {
                _inner = inner;
            }

            public override bool CanResetValue(object component) => _inner.CanResetValue(component);
            public override Type ComponentType => _inner.ComponentType;
            public override object GetValue(object component) => _inner.GetValue(component);
            public override bool IsReadOnly => _inner.IsReadOnly;
            public override Type PropertyType => _inner.PropertyType;
            public override void ResetValue(object component) => _inner.ResetValue(component);
            public override void SetValue(object component, object value) => _inner.SetValue(component, value);
            public override bool ShouldSerializeValue(object component) => _inner.ShouldSerializeValue(component);

            public override object GetEditor(Type editorBaseType)
            {
                if (editorBaseType == typeof(UITypeEditor) && _inner.Converter is ValueReferenceTypeConverter)
                    return ExpressionEditor;

                return _inner.GetEditor(editorBaseType);
            }
        }

        private sealed class ReferenceCountPropertyDescriptor : PropertyDescriptor
        {
            private readonly Type _componentType;

            public ReferenceCountPropertyDescriptor(Type componentType, int order)
                : base("ReferenceCount", new Attribute[] { new PropertyGridOrderAttribute(order), ReadOnlyAttribute.Yes })
            {
                _componentType = componentType;
            }

            public override string Category => LanguageManager.Instance.GetString("Category_References");
            public override string DisplayName => LanguageManager.Instance.GetString("DisplayName_ReferenceCount");
            public override Type ComponentType => _componentType;
            public override bool IsReadOnly => true;
            public override Type PropertyType => typeof(int);
            public override bool CanResetValue(object component) => false;
            public override object GetValue(object component) => GetReferenceUsages(component).Sum(x => x.Count);
            public override void ResetValue(object component) { }
            public override void SetValue(object component, object value) { }
            public override bool ShouldSerializeValue(object component) => false;
        }

        private sealed class ReferenceUsagePropertyDescriptor : PropertyDescriptor
        {
            private static readonly TypeConverter NavigationConverter = new();
            private readonly Type _componentType;
            private readonly ScriptReferenceUsage _usage;
            private readonly int _index;
            private readonly ReferenceNavigationPropertyEditor _editor;

            public ReferenceUsagePropertyDescriptor(
                Type componentType,
                string name,
                ScriptReferenceUsage usage,
                int index,
                int order)
                : base(name, new Attribute[] { new PropertyGridOrderAttribute(order) })
            {
                _componentType = componentType;
                _usage = usage ?? throw new ArgumentNullException(nameof(usage));
                _index = index;
                _editor = new ReferenceNavigationPropertyEditor(_usage);
            }

            public override string Category => LanguageManager.Instance.GetString("Category_References");
            public override string DisplayName => $"{LanguageManager.Instance.GetString("DisplayName_ReferencedBy")} {_index}";
            public override Type ComponentType => _componentType;
            public override bool IsReadOnly => false;
            public override Type PropertyType => typeof(string);
            public override TypeConverter Converter => NavigationConverter;
            public override bool CanResetValue(object component) => false;
            public override object GetValue(object component) => _usage.Count > 1 ? $"{_usage} ×{_usage.Count}" : _usage.ToString();

            public override object GetEditor(Type editorBaseType) =>
                editorBaseType == typeof(UITypeEditor) ? _editor : base.GetEditor(editorBaseType);

            public override void ResetValue(object component) { }
            public override void SetValue(object component, object value) { }
            public override bool ShouldSerializeValue(object component) => false;
        }
    }
}
