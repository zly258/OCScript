using ModelScript.Expressions;
using ModelScript.Expressions.Evaluation;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ModelScript.Infrastructure.Helpers
{
    /// <summary>
    /// Model-level parameter/expression evaluation entry point. Parameters are direct inputs; expressions are named derived values.
    /// </summary>
    public static class ParameterHelper
    {

        public static Dictionary<string, object> GetScriptValues(
            IEnumerable<ScriptParameterInfo> parameters,
            IEnumerable<ScriptExpressionInfo> expressions)
        {
            var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            IEnumerable<IGrouping<string, ScriptParameterInfo>> parameterGroups = (parameters ?? Enumerable.Empty<ScriptParameterInfo>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase);
            foreach (IGrouping<string, ScriptParameterInfo> group in parameterGroups.Where(g => g.Count() == 1))
            {
                ScriptParameterInfo parameter = group.First();
                if (TryConvertParameterValue(parameter.DefaultValue, parameter.ParameterType, out object parameterValue))
                    values[parameter.Name] = parameterValue;
            }

            foreach (ScriptExpressionInfo expression in expressions ?? Enumerable.Empty<ScriptExpressionInfo>())
            {
                if (expression == null)
                    continue;
                expression.CalculatedValue = string.Empty;
                expression.ErrorMessage = null;
            }

            var expressionMap = (expressions ?? Enumerable.Empty<ScriptExpressionInfo>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() == 1)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in expressionMap.Keys.ToList())
                EvaluateExpression(name, values, expressionMap, visiting);

            return values;
        }


        private static object EvaluateExpression(
            string name,
            Dictionary<string, object> values,
            Dictionary<string, ScriptExpressionInfo> expressions,
            HashSet<string> visiting)
        {
            if (values.TryGetValue(name, out object existing))
                return existing;
            if (!expressions.TryGetValue(name, out ScriptExpressionInfo definition))
                return null;

            if (!visiting.Add(name))
            {
                definition.CalculatedValue = string.Empty;
                definition.ErrorMessage = ModelScript.Localization.LanguageManager.Instance.GetString("Error_ExpressionCycle");
                return null;
            }

            foreach (string variable in ExpressionEngine.GetVariables(definition.Expression ?? string.Empty))
            {
                if (!values.ContainsKey(variable) && expressions.TryGetValue(variable, out ScriptExpressionInfo dependency))
                {
                    EvaluateExpression(variable, values, expressions, visiting);
                    if (!values.ContainsKey(variable) && !string.IsNullOrWhiteSpace(dependency.ErrorMessage))
                    {
                        visiting.Remove(name);
                        definition.CalculatedValue = string.Empty;
                        definition.ErrorMessage = dependency.ErrorMessage;
                        return null;
                    }
                }
            }

            ExpressionEvaluationResult result = ExpressionEngine.Evaluate(definition.Expression ?? string.Empty, values);
            visiting.Remove(name);

            if (!result.Success)
            {
                definition.CalculatedValue = string.Empty;
                definition.ErrorMessage = result.ErrorMessage;
                return null;
            }

            object raw;
            try
            {
                raw = ConvertExpressionValue(result.RawValue, definition.ExpressionType);
            }
            catch (Exception ex)
            {
                definition.CalculatedValue = string.Empty;
                definition.ErrorMessage = ex.Message;
                return null;
            }
            values[name] = raw;
            definition.CalculatedValue = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
            definition.ErrorMessage = null;
            return raw;
        }


        internal static object ConvertExpressionValue(object value, ParameterTypeEnum type)
        {
            switch (type)
            {
                case ParameterTypeEnum.Integer:
                {
                    double numeric = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                    if (!double.IsFinite(numeric)
                        || numeric < int.MinValue
                        || numeric > int.MaxValue
                        || Math.Truncate(numeric) != numeric)
                    {
                        throw new InvalidCastException(ModelScript.Localization.LanguageManager.Instance.GetString(
                            "Converter_InvalidInteger",
                            Convert.ToString(value, CultureInfo.InvariantCulture)));
                    }

                    return (int)numeric;
                }
                case ParameterTypeEnum.Double:
                case ParameterTypeEnum.Degree:
                {
                    double numeric = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                    if (!double.IsFinite(numeric))
                    {
                        throw new InvalidCastException(ModelScript.Localization.LanguageManager.Instance.GetString(
                            "Converter_InvalidFiniteNumber",
                            Convert.ToString(value, CultureInfo.InvariantCulture)));
                    }

                    return numeric;
                }
                case ParameterTypeEnum.Boolean:
                    if (value is bool boolean) return boolean;
                    if (value is string text && bool.TryParse(text, out bool parsed)) return parsed;
                    throw new InvalidCastException(ModelScript.Localization.LanguageManager.Instance.GetString("Converter_InvalidBoolean", Convert.ToString(value, CultureInfo.InvariantCulture)));
                case ParameterTypeEnum.String:
                    return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
                default:
                    return value;
            }
        }

        public static bool TryConvertParameterValue(string text, ParameterTypeEnum type, out object value)
        {
            text ??= string.Empty;
            value = null;
            switch (type)
            {
                case ParameterTypeEnum.Integer:
                    if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer) ||
                        int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out integer))
                    {
                        value = integer;
                        return true;
                    }
                    return false;
                case ParameterTypeEnum.Double:
                case ParameterTypeEnum.Degree:
                    if ((double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ||
                         double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out number))
                        && double.IsFinite(number))
                    {
                        value = number;
                        return true;
                    }
                    return false;
                case ParameterTypeEnum.Boolean:
                    if (bool.TryParse(text, out bool boolean))
                    {
                        value = boolean;
                        return true;
                    }
                    return false;
                case ParameterTypeEnum.String:
                    value = text;
                    return true;
                default:
                    return false;
            }
        }
    }
}
