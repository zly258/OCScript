using ModelScript.Localization;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace ModelScript.Presentation.Converters
{
    /// <summary>
    /// Displays enum values using localized descriptions. Core enums may store a localization
    /// resource key in a standard DescriptionAttribute; Editor-local enums may still use
    /// LocalizedDescriptionAttribute directly.
    /// </summary>
    public class EnumTypeConverter : EnumConverter
    {
        private readonly Type _enumType;

        public EnumTypeConverter(Type type) : base(type)
        {
            _enumType = type;
        }

        public override bool CanConvertTo(ITypeDescriptorContext context, Type destType) =>
            destType == typeof(string) || base.CanConvertTo(context, destType);

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destType)
        {
            if (destType != typeof(string) || value == null)
                return base.ConvertTo(context, culture, value, destType);

            return GetDisplayText(_enumType, value);
        }

        public static string GetDisplayText<TEnum>(TEnum value) where TEnum : struct, Enum =>
            GetDisplayText(typeof(TEnum), value);

        public static string GetDisplayText(Type enumType, object value)
        {
            if (enumType == null || !enumType.IsEnum || value == null)
                return Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;

            string name = Enum.GetName(enumType, value);
            if (string.IsNullOrWhiteSpace(name))
                return Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;

            FieldInfo field = enumType.GetField(name);
            DescriptionAttribute description = field?.GetCustomAttribute<DescriptionAttribute>();
            if (description == null)
                return name;

            return description is LocalizedDescriptionAttribute
                ? description.Description
                : LanguageManager.Instance.GetString(description.Description);
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type srcType) =>
            srcType == typeof(string) || base.CanConvertFrom(context, srcType);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is not string text)
                return base.ConvertFrom(context, culture, value);

            foreach (FieldInfo field in _enumType.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                DescriptionAttribute description = field.GetCustomAttribute<DescriptionAttribute>();
                if (description == null)
                    continue;

                string display = GetDisplayText(_enumType, Enum.Parse(_enumType, field.Name));
                if (string.Equals(text, display, StringComparison.Ordinal))
                    return Enum.Parse(_enumType, field.Name);
            }

            return Enum.Parse(_enumType, text);
        }
    }
}
