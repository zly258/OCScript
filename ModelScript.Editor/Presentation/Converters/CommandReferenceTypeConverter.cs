using ModelScript.Application.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace ModelScript.Presentation.Converters
{
    /// <summary>Command reference converter. Values persist as stable command IDs while the UI shows names and short IDs.</summary>
    public sealed class CommandReferenceTypeConverter : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ids = new() { string.Empty };
            ids.AddRange(ScriptCommandReferenceService.GetOptions(context?.Instance, context?.PropertyDescriptor?.Name)
                .Select(x => x.Id));
            return new StandardValuesCollection(ids);
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string text)
                return text;
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is string id)
                return ScriptCommandReferenceService.GetDisplayText(context?.Instance, context?.PropertyDescriptor?.Name, id);
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
