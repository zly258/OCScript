using System;
using System.Globalization;

namespace ModelScript.Infrastructure.Helpers
{
    internal static class BooleanValueParser
    {
        public static bool TryParse(object value, out bool result)
        {
            result = false;
            if (value is bool boolean)
            {
                result = boolean;
                return true;
            }

            if (value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal)
            {
                double numeric = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (!double.IsFinite(numeric))
                    return false;

                result = Math.Abs(numeric) > 1e-12;
                return true;
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (bool.TryParse(text, out bool parsedBoolean))
            {
                result = parsedBoolean;
                return true;
            }

            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                && double.IsFinite(number))
            {
                result = Math.Abs(number) > 1e-12;
                return true;
            }

            return false;
        }
    }
}
