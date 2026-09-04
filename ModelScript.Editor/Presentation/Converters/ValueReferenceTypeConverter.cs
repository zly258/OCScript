using System;
using System.ComponentModel;
using System.Globalization;

namespace ModelScript.Presentation.Converters
{
    public sealed class ValueReferenceTypeConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => false;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => false;
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => value is string text ? text.Trim() : base.ConvertFrom(context, culture, value);
    }
}
