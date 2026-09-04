using System;

namespace ModelScript.Presentation.PropertyGrid
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class PropertyGridOrderAttribute : Attribute
    {
        public PropertyGridOrderAttribute(int order) => Order = order;
        public int Order { get; }
    }
}
