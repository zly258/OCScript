using ModelScript.Presentation.Converters;
using ModelScript.Presentation.PropertyGrid.Editors;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;

namespace ModelScript.Presentation.PropertyGrid
{
    /// <summary>
    /// TypeDescriptionProvider that provides custom ordering and UITypeEditors
    /// for objects edited in the Windows Forms PropertyGrid.
    /// </summary>
    internal static class PropertyGridTypeDescriptionProvider
    {
        private static readonly HashSet<Type> RegisteredTypes = new();
        private static readonly object SyncRoot = new();

        public static void Prepare(object instance)
        {
            if (instance == null)
                return;

            Type type = instance.GetType();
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

        private sealed class OrderedTypeDescriptionProvider : TypeDescriptionProvider
        {
            public OrderedTypeDescriptionProvider(TypeDescriptionProvider parent)
                : base(parent)
            {
            }

            public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance) =>
                new OrderedCustomTypeDescriptor(base.GetTypeDescriptor(objectType, instance));
        }

        private sealed class OrderedCustomTypeDescriptor : CustomTypeDescriptor
        {
            public OrderedCustomTypeDescriptor(ICustomTypeDescriptor parent)
                : base(parent)
            {
            }

            public override PropertyDescriptorCollection GetProperties() => Wrap(base.GetProperties());

            public override PropertyDescriptorCollection GetProperties(Attribute[] attributes) => Wrap(base.GetProperties(attributes));

            private static PropertyDescriptorCollection Wrap(PropertyDescriptorCollection properties)
            {
                if (properties == null || properties.Count == 0)
                    return properties;

                List<PropertyDescriptor> list = properties
                    .Cast<PropertyDescriptor>()
                    .Select(p => (PropertyDescriptor)new OrderedPropertyDescriptor(p))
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
    }
}
