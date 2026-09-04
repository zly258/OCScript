using ModelScript.Localization;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Expressions.Parameters
{
    /// <summary>
    /// Parameters store only their direct default values; named expressions are evaluated centrally by the document-level ParameterHelper.
    /// </summary>
    public static class ParameterValueEvaluator
    {
        public static ParameterEvaluationResult Evaluate(IList<ScriptParameterInfo> parameters)
        {
            var result = new ParameterEvaluationResult();
            var actual = parameters ?? new List<ScriptParameterInfo>();
            HashSet<string> duplicateNames = actual
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (string duplicateName in duplicateNames)
                result.Errors.Add(new ParameterEvaluationError(null, LanguageManager.Instance.GetString("Evaluation_DuplicateParameter", duplicateName)));

            foreach (ScriptParameterInfo parameter in actual.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name)))
            {
                if (duplicateNames.Contains(parameter.Name))
                    continue;
                if (!ParameterHelper.TryConvertParameterValue(parameter.DefaultValue, parameter.ParameterType, out object value))
                {
                    result.Errors.Add(new ParameterEvaluationError(
                        null,
                        LanguageManager.Instance.GetString("Validation_ParameterDefaultTypeMismatch", parameter.Name, parameter.ParameterType)));
                    continue;
                }
                result.Values[parameter.Name] = value;
            }
            return result;
        }
    }
}
