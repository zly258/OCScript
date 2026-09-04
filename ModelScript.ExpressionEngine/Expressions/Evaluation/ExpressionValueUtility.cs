using System;
using System.Globalization;

namespace ModelScript.Expressions.Evaluation
{
    internal static class ExpressionValueUtility
    {
        public static bool TryConvertToDouble(object value, out double result)
        {
            result = 0d;
            if (value == null)
            {
                return false;
            }

            if (value is double doubleValue)
            {
                result = doubleValue;
                return double.IsFinite(result);
            }

            if (value is float floatValue)
            {
                result = floatValue;
                return float.IsFinite(floatValue);
            }

            if (value is int intValue)
            {
                result = intValue;
                return true;
            }

            if (value is long longValue)
            {
                result = longValue;
                return true;
            }

            if (value is short shortValue)
            {
                result = shortValue;
                return true;
            }

            if (value is decimal decimalValue)
            {
                result = Convert.ToDouble(decimalValue, CultureInfo.InvariantCulture);
                return true;
            }

            if (value is bool boolValue)
            {
                result = boolValue ? 1d : 0d;
                return true;
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            bool parsed = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out result)
                || double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out result);
            return parsed && double.IsFinite(result);
        }

        public static double ConvertToDouble(object value, string errorMessage)
        {
            if (TryConvertToDouble(value, out double result))
            {
                return result;
            }

            throw new InvalidOperationException(errorMessage);
        }

        public static bool IsTrue(object value)
        {
            if (value is bool boolValue)
            {
                return boolValue;
            }

            if (TryConvertToDouble(value, out double numericValue))
            {
                return Math.Abs(numericValue) >= 1e-12;
            }

            return !string.IsNullOrWhiteSpace(ConvertToString(value));
        }

        public static string ConvertToString(object value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            if (value is string text)
            {
                return text;
            }

            if (value is IFormattable formattable)
            {
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            }

            return value.ToString();
        }

        public static int Compare(object left, object right)
        {
            if (TryConvertToDouble(left, out double leftNumeric)
                && TryConvertToDouble(right, out double rightNumeric))
            {
                return leftNumeric.CompareTo(rightNumeric);
            }

            return string.Compare(ConvertToString(left), ConvertToString(right), StringComparison.OrdinalIgnoreCase);
        }
    }
}
