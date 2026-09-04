using ModelScript.Localization;
using ModelScript.Scripting.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace ModelScript.Presentation.Converters
{
    /// <summary>Converts a 3D point to and from the strict X,Y,Z text form.</summary>
    public sealed class PointStringConverter : ExpandableObjectConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
            destinationType == typeof(string) || destinationType == typeof(PointString) || base.CanConvertTo(context, destinationType);

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string text)
            {
                if (TryParse(text, out PointString point, out string error))
                    return point;
                throw new FormatException(error);
            }

            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is PointString point)
                return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", point.X ?? "0", point.Y ?? "0", point.Z ?? "0");

            return base.ConvertTo(context, culture, value, destinationType);
        }

        public static bool TryParse(string text, out PointString point, out string error)
        {
            point = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(text))
            {
                point = new PointString();
                return true;
            }

            List<string> parts = SplitTopLevel(text.Trim());
            if (parts.Count != 3)
            {
                error = LanguageManager.Instance.GetString("Converter_PointFormat");
                return false;
            }

            point = new PointString
            {
                X = parts[0].Trim(),
                Y = parts[1].Trim(),
                Z = parts[2].Trim()
            };
            return true;
        }

        private static List<string> SplitTopLevel(string value)
        {
            List<string> parts = new List<string>();
            int depth = 0;
            int start = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '(' || c == '[' || c == '{')
                    depth++;
                else if (c == ')' || c == ']' || c == '}')
                    depth = Math.Max(0, depth - 1);
                else if (c == ',' && depth == 0)
                {
                    parts.Add(value.Substring(start, i - start).Trim());
                    start = i + 1;
                }
            }

            parts.Add(value.Substring(start).Trim());
            return parts;
        }
    }
}
