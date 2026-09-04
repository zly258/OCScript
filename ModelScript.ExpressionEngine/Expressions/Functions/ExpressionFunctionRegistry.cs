using ModelScript.Expressions.Localization;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ModelScript.Expressions.Evaluation;

namespace ModelScript.Expressions.Functions
{
    /// <summary>
    /// Registry of built-in expression functions.
    /// </summary>
    public static class ExpressionFunctionRegistry
    {
        public static bool IsFunctionName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            switch (name.ToLowerInvariant())
            {
                case "min":
                case "max":
                case "abs":
                case "round":
                case "ceil":
                case "floor":
                case "sqrt":
                case "sin":
                case "cos":
                case "tan":
                case "sindeg":
                case "cosdeg":
                case "tandeg":
                case "pow":
                case "log":
                case "log10":
                case "exp":
                case "asin":
                case "acos":
                case "atan":
                case "trunc":
                case "sign":
                case "if":
                case "iff":
                case "int":
                case "double":
                case "concat":
                case "split":
                case "extract":
                case "clamp":
                case "atan2":
                case "atan2rad":
                case "hypot":
                case "deg2rad":
                case "rad2deg":
                case "sinrad":
                case "cosrad":
                case "tanrad":
                case "asinrad":
                case "acosrad":
                case "atanrad":
                case "sinh":
                case "cosh":
                case "tanh":
                case "lerp":
                case "mod":
                case "pi":
                case "e":
                case "len":
                case "length":
                case "upper":
                case "lower":
                case "trim":
                case "contains":
                case "replace":
                case "startswith":
                case "endswith":
                case "format":
                    return true;
                default:
                    return false;
            }
        }

        public static object Evaluate(string name, IList<object> arguments)
        {
            string functionName = name == null ? string.Empty : name.ToLowerInvariant();
            switch (functionName)
            {
                case "min":
                    RequireCount(name, arguments, 2);
                    return Math.Min(ToDouble(arguments[0]), ToDouble(arguments[1]));
                case "max":
                    RequireCount(name, arguments, 2);
                    return Math.Max(ToDouble(arguments[0]), ToDouble(arguments[1]));
                case "abs":
                    RequireCount(name, arguments, 1);
                    return Math.Abs(ToDouble(arguments[0]));
                case "round":
                    RequireCount(name, arguments, 1, 2);
                    if (arguments.Count == 2)
                    {
                        int digits = ToIndex(arguments[1]);
                        if (digits < 0 || digits > 15)
                            throw new InvalidOperationException(ExpressionText.RoundDigitsRange);
                        return Math.Round(ToDouble(arguments[0]), digits, MidpointRounding.AwayFromZero);
                    }
                    return Math.Round(ToDouble(arguments[0]), MidpointRounding.AwayFromZero);
                case "ceil":
                    RequireCount(name, arguments, 1);
                    return Math.Ceiling(ToDouble(arguments[0]));
                case "floor":
                    RequireCount(name, arguments, 1);
                    return Math.Floor(ToDouble(arguments[0]));
                case "sqrt":
                    RequireCount(name, arguments, 1);
                    double sqrtValue = ToDouble(arguments[0]);
                    if (sqrtValue < 0)
                    {
                        throw new InvalidOperationException(ExpressionText.SqrtNonNegative);
                    }
                    return Math.Sqrt(sqrtValue);
                case "sin":
                case "sindeg":
                    RequireCount(name, arguments, 1);
                    return Math.Sin(ToRadians(ToDouble(arguments[0])));
                case "cos":
                case "cosdeg":
                    RequireCount(name, arguments, 1);
                    return Math.Cos(ToRadians(ToDouble(arguments[0])));
                case "tan":
                case "tandeg":
                    RequireCount(name, arguments, 1);
                    return Math.Tan(ToRadians(ToDouble(arguments[0])));
                case "pow":
                    RequireCount(name, arguments, 2);
                    return Math.Pow(ToDouble(arguments[0]), ToDouble(arguments[1]));
                case "log":
                    RequireCount(name, arguments, 1);
                    return Math.Log(ToDouble(arguments[0]));
                case "log10":
                    RequireCount(name, arguments, 1);
                    return Math.Log10(ToDouble(arguments[0]));
                case "exp":
                    RequireCount(name, arguments, 1);
                    return Math.Exp(ToDouble(arguments[0]));
                case "asin":
                    RequireCount(name, arguments, 1);
                    return Math.Asin(ToDouble(arguments[0])) * 180d / Math.PI;
                case "acos":
                    RequireCount(name, arguments, 1);
                    return Math.Acos(ToDouble(arguments[0])) * 180d / Math.PI;
                case "atan":
                    RequireCount(name, arguments, 1);
                    return Math.Atan(ToDouble(arguments[0])) * 180d / Math.PI;
                case "trunc":
                    RequireCount(name, arguments, 1);
                    return Math.Truncate(ToDouble(arguments[0]));
                case "sign":
                    RequireCount(name, arguments, 1);
                    return Math.Sign(ToDouble(arguments[0]));
                case "if":
                case "iff":
                    RequireCount(name, arguments, 3);
                    return ExpressionValueUtility.IsTrue(arguments[0]) ? arguments[1] : arguments[2];
                case "int":
                    RequireCount(name, arguments, 1);
                    return EvaluateInt(arguments[0]);
                case "double":
                    RequireCount(name, arguments, 1);
                    return EvaluateDouble(arguments[0]);
                case "concat":
                    RequireCount(name, arguments, 3);
                    return ExpressionValueUtility.ConvertToString(arguments[0])
                        + ExpressionValueUtility.ConvertToString(arguments[2])
                        + ExpressionValueUtility.ConvertToString(arguments[1]);
                case "split":
                    RequireCount(name, arguments, 3);
                    return EvaluateSplit(arguments[0], arguments[1], arguments[2]);
                case "extract":
                    RequireCount(name, arguments, 2);
                    return EvaluateExtract(arguments[0], arguments[1]);
                case "clamp":
                    RequireCount(name, arguments, 3);
                    return Math.Clamp(ToDouble(arguments[0]), ToDouble(arguments[1]), ToDouble(arguments[2]));
                case "atan2":
                    RequireCount(name, arguments, 2);
                    return Math.Atan2(ToDouble(arguments[0]), ToDouble(arguments[1])) * 180d / Math.PI;
                case "atan2rad":
                    RequireCount(name, arguments, 2);
                    return Math.Atan2(ToDouble(arguments[0]), ToDouble(arguments[1]));
                case "hypot":
                    RequireCount(name, arguments, 2);
                    double hx = ToDouble(arguments[0]);
                    double hy = ToDouble(arguments[1]);
                    return Math.Sqrt(hx * hx + hy * hy);
                case "deg2rad":
                    RequireCount(name, arguments, 1);
                    return ToRadians(ToDouble(arguments[0]));
                case "rad2deg":
                    RequireCount(name, arguments, 1);
                    return ToDouble(arguments[0]) * 180.0 / Math.PI;
                case "sinrad":
                    RequireCount(name, arguments, 1);
                    return Math.Sin(ToDouble(arguments[0]));
                case "cosrad":
                    RequireCount(name, arguments, 1);
                    return Math.Cos(ToDouble(arguments[0]));
                case "tanrad":
                    RequireCount(name, arguments, 1);
                    return Math.Tan(ToDouble(arguments[0]));
                case "asinrad":
                    RequireCount(name, arguments, 1);
                    return Math.Asin(ToDouble(arguments[0]));
                case "acosrad":
                    RequireCount(name, arguments, 1);
                    return Math.Acos(ToDouble(arguments[0]));
                case "atanrad":
                    RequireCount(name, arguments, 1);
                    return Math.Atan(ToDouble(arguments[0]));
                case "sinh":
                    RequireCount(name, arguments, 1);
                    return Math.Sinh(ToDouble(arguments[0]));
                case "cosh":
                    RequireCount(name, arguments, 1);
                    return Math.Cosh(ToDouble(arguments[0]));
                case "tanh":
                    RequireCount(name, arguments, 1);
                    return Math.Tanh(ToDouble(arguments[0]));
                case "lerp":
                    RequireCount(name, arguments, 3);
                    double la = ToDouble(arguments[0]);
                    double lb = ToDouble(arguments[1]);
                    double lt = ToDouble(arguments[2]);
                    return la + (lb - la) * lt;
                case "mod":
                    RequireCount(name, arguments, 2);
                    double mx = ToDouble(arguments[0]);
                    double my = ToDouble(arguments[1]);
                    if (Math.Abs(my) < 1e-12)
                        throw new InvalidOperationException("Modulo by zero is undefined.");
                    return mx % my;
                case "pi":
                    RequireCount(name, arguments, 0);
                    return Math.PI;
                case "e":
                    RequireCount(name, arguments, 0);
                    return Math.E;
                case "len":
                case "length":
                    RequireCount(name, arguments, 1);
                    return ExpressionValueUtility.ConvertToString(arguments[0]).Length;
                case "upper":
                    RequireCount(name, arguments, 1);
                    return ExpressionValueUtility.ConvertToString(arguments[0]).ToUpperInvariant();
                case "lower":
                    RequireCount(name, arguments, 1);
                    return ExpressionValueUtility.ConvertToString(arguments[0]).ToLowerInvariant();
                case "trim":
                    RequireCount(name, arguments, 1);
                    return ExpressionValueUtility.ConvertToString(arguments[0]).Trim();
                case "contains":
                    RequireCount(name, arguments, 2);
                    return ExpressionValueUtility.ConvertToString(arguments[0])
                        .Contains(ExpressionValueUtility.ConvertToString(arguments[1]), StringComparison.OrdinalIgnoreCase);
                case "replace":
                    RequireCount(name, arguments, 3);
                    return ExpressionValueUtility.ConvertToString(arguments[0])
                        .Replace(ExpressionValueUtility.ConvertToString(arguments[1]), ExpressionValueUtility.ConvertToString(arguments[2]), StringComparison.OrdinalIgnoreCase);
                case "startswith":
                    RequireCount(name, arguments, 2);
                    return ExpressionValueUtility.ConvertToString(arguments[0])
                        .StartsWith(ExpressionValueUtility.ConvertToString(arguments[1]), StringComparison.OrdinalIgnoreCase);
                case "endswith":
                    RequireCount(name, arguments, 2);
                    return ExpressionValueUtility.ConvertToString(arguments[0])
                        .EndsWith(ExpressionValueUtility.ConvertToString(arguments[1]), StringComparison.OrdinalIgnoreCase);
                case "format":
                    RequireCount(name, arguments, 2);
                    string fmt = ExpressionValueUtility.ConvertToString(arguments[1]);
                    if (arguments[0] is IFormattable formattable)
                        return formattable.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
                    return ExpressionValueUtility.ConvertToString(arguments[0]);
                default:
                    throw new InvalidOperationException(ExpressionText.UnknownFunction(name));
            }
        }

        private static double EvaluateExtract(object value, object index)
        {
            MatchCollection matches = Regex.Matches(
                ExpressionValueUtility.ConvertToString(value),
                @"[-+]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][-+]?\d+)?");
            int position = ToIndex(index);
            if (position < 0 || position >= matches.Count)
            {
                throw new InvalidOperationException(ExpressionText.IndexOutOfRange);
            }

            return ToDouble(matches[position].Value);
        }

        private static string EvaluateSplit(object value, object separator, object index)
        {
            string separatorText = ExpressionValueUtility.ConvertToString(separator);
            if (separatorText.Length == 0)
            {
                throw new InvalidOperationException(ExpressionText.SplitSeparatorEmpty);
            }

            string[] items = ExpressionValueUtility.ConvertToString(value)
                .Split(new[] { separatorText }, StringSplitOptions.None);
            int position = ToIndex(index);
            if (position < 0 || position >= items.Length)
            {
                throw new InvalidOperationException(ExpressionText.IndexOutOfRange);
            }

            return items[position];
        }

        private static int EvaluateInt(object value)
        {
            string text = ExpressionValueUtility.ConvertToString(value);
            if (int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int result)
                || int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.CurrentCulture, out result))
            {
                return result;
            }

            throw new InvalidOperationException(ExpressionText.IntegerConversionFailed);
        }

        private static double EvaluateDouble(object value)
        {
            return ToDouble(value);
        }

        private static int ToIndex(object value)
        {
            double numeric = ToDouble(value);
            if (!double.IsFinite(numeric)
                || numeric < int.MinValue
                || numeric > int.MaxValue
                || Math.Truncate(numeric) != numeric)
            {
                throw new InvalidOperationException(ExpressionText.IndexMustBeInteger);
            }

            return (int)numeric;
        }

        private static double ToDouble(object value)
        {
            return ExpressionValueUtility.ConvertToDouble(value, ExpressionText.FunctionArgumentNumeric);
        }

        private static double ToRadians(double degree)
        {
            return degree * Math.PI / 180.0;
        }

        private static void RequireCount(string name, IList<object> arguments, int count)
        {
            if (arguments == null || arguments.Count != count)
            {
                throw new InvalidOperationException(ExpressionText.ArgumentCount(name, count));
            }
        }

        private static void RequireCount(string name, IList<object> arguments, int minCount, int maxCount)
        {
            if (arguments == null || arguments.Count < minCount || arguments.Count > maxCount)
            {
                throw new InvalidOperationException(ExpressionText.ArgumentRange(name, minCount, maxCount));
            }
        }
    }
}
