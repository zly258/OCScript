using ModelScript.Localization;
using System;
using System.ComponentModel;
using System.Globalization;

namespace ModelScript.Presentation.Converters
{
    /// <summary>Boolean converter using the active UI language.</summary>
    public sealed class BooleanTypeConverter : BooleanConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string text)
            {
                string normalized = text.Trim();
                if (bool.TryParse(normalized, out bool booleanValue))
                    return booleanValue;
                if (string.Equals(normalized, LanguageManager.Instance.GetString("Value_Yes"), StringComparison.OrdinalIgnoreCase))
                    return true;
                if (string.Equals(normalized, LanguageManager.Instance.GetString("Value_No"), StringComparison.OrdinalIgnoreCase))
                    return false;
                throw new FormatException(LanguageManager.Instance.GetString("Converter_InvalidBoolean", text));
            }

            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is bool booleanValue)
                return LanguageManager.Instance.GetString(booleanValue ? "Value_Yes" : "Value_No");

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
