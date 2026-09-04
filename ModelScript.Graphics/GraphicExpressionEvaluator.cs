using ModelScript.Expressions;
using ModelScript.Expressions.Evaluation;
using ModelScript.Localization;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Common;
using System;
using System.Collections.Generic;

namespace ModelScript.Graphics
{
    public static class GraphicExpressionEvaluator
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        public static double Evaluate(string expression, BaseCommand owner)
        {
            return Evaluate(expression, owner?.ScriptParameterValues);
        }

        public static double Evaluate(string expression, IDictionary<string, object> parameterValues)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new InvalidOperationException(T("Graphics_ValueExpressionEmpty"));

            ExpressionEvaluationResult result = ExpressionEngine.Evaluate(expression, parameterValues);
            if (!result.Success)
                throw new InvalidOperationException(T("Graphics_ValueExpressionInvalid", expression, result.ErrorMessage));
            if (!result.TryGetDouble(out double value))
                throw new InvalidOperationException(T("Graphics_ValueExpressionNotNumeric", expression));

            return value;
        }

        public static int EvaluateInteger(string expression, BaseCommand owner, int minimum)
        {
            return EvaluateInteger(expression, owner?.ScriptParameterValues, minimum);
        }

        public static int EvaluateInteger(string expression, IDictionary<string, object> parameterValues, int minimum)
        {
            double numeric = Evaluate(expression, parameterValues);
            if (numeric < int.MinValue || numeric > int.MaxValue || Math.Truncate(numeric) != numeric)
                throw new InvalidOperationException(T("Graphics_ValueExpressionNotInteger", expression));

            int value = (int)numeric;
            if (value < minimum)
                throw new InvalidOperationException(T("Graphics_ValueExpressionMinimum", expression, minimum));

            return value;
        }

        public static string EvaluateText(string expression, BaseCommand owner)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new InvalidOperationException(T("Graphics_ValueExpressionEmpty"));

            ExpressionEvaluationResult result = ExpressionEngine.Evaluate(expression, owner?.ScriptParameterValues);
            if (!result.Success)
                throw new InvalidOperationException(T("Graphics_ValueExpressionInvalid", expression, result.ErrorMessage));
            if (result.RawValue is not string text)
                throw new InvalidOperationException(T("Graphics_ValueExpressionNotText", expression));

            return text;
        }

        public static GraphicPoint3D EvaluatePoint(PointString point, BaseCommand owner)
        {
            ArgumentNullException.ThrowIfNull(point);
            return new GraphicPoint3D(
                Evaluate(point.X, owner),
                Evaluate(point.Y, owner),
                Evaluate(point.Z, owner));
        }

        public static GraphicPoint3D EvaluatePoint(PointString point, IDictionary<string, object> parameterValues)
        {
            ArgumentNullException.ThrowIfNull(point);
            return new GraphicPoint3D(
                Evaluate(point.X, parameterValues),
                Evaluate(point.Y, parameterValues),
                Evaluate(point.Z, parameterValues));
        }
    }
}
