using ModelScript.Expressions;
using ModelScript.Expressions.Parameters;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Models.Results;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace ModelScript.Application.Services
{
    /// <summary>Deterministic model validation performed before saving and running.</summary>
    public sealed class ScriptValidator
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);
        public ScriptValidationResult ValidateForSave(ScriptInfo script) => ValidateCommon(script);

        public ScriptValidationResult ValidateForRun(ScriptInfo script)
        {
            ScriptValidationResult result = ValidateCommon(script);
            if (script != null && (script.InputCommands == null || script.InputCommands.Count == 0))
                result.AddError(T("Validation_NoCommands"));
            return result;
        }

        private static ScriptValidationResult ValidateCommon(ScriptInfo script)
        {
            ScriptValidationResult result = new ScriptValidationResult();
            if (script == null)
            {
                result.AddError(T("Validation_NoScript"));
                return result;
            }

            ScriptModelContextService.Normalize(script);
            if (string.IsNullOrWhiteSpace(script.Id))
                result.AddError(T("Validation_ScriptIdEmpty"));
            else if (!IsStableId(script.Id))
                result.AddError(T("Validation_ScriptIdInvalid", script.Id));
            if (string.IsNullOrWhiteSpace(script.Name)) result.AddError(T("Validation_ScriptNameEmpty"));

            Dictionary<string, object> values = ValidateParametersAndExpressions(script, result);
            ValidateCommandsAndTransforms(script, result);
            ValidateCommandReferences(script, result);
            ValidateCommandDependencyCycles(script, result);
            ValidateValueReferences(script, result, values);
            return result;
        }

        private static Dictionary<string, object> ValidateParametersAndExpressions(ScriptInfo script, ScriptValidationResult result)
        {
            List<string> parameterNames = new();
            foreach (ScriptParameterInfo parameter in script.ScriptParameterInfos)
            {
                if (parameter == null) { result.AddError(T("Validation_NullParameter")); continue; }
                if (string.IsNullOrWhiteSpace(parameter.Name)) { result.AddError(T("Validation_ParameterNameEmpty")); continue; }
                if (!ExpressionIdentifier.IsValidName(parameter.Name))
                    result.AddError(T("Validation_ValueNameInvalid", parameter.Name));
                parameterNames.Add(parameter.Name.Trim());
            }

            ParameterEvaluationResult parameterResult = new ParameterValueEvaluator().Evaluate(script.ScriptParameterInfos);
            foreach (ParameterEvaluationError error in parameterResult.Errors)
                result.AddError(error.ToString());

            List<string> expressionNames = new();
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions)
            {
                if (expression == null) { result.AddError(T("Validation_NullExpression")); continue; }
                if (string.IsNullOrWhiteSpace(expression.Name))
                {
                    result.AddError(T("Validation_ExpressionNameEmpty"));
                }
                else
                {
                    if (!ExpressionIdentifier.IsValidName(expression.Name))
                        result.AddError(T("Validation_ValueNameInvalid", expression.Name));
                    expressionNames.Add(expression.Name.Trim());
                }
                if (string.IsNullOrWhiteSpace(expression.Expression)) result.AddError(T("Validation_ExpressionContentEmpty", expression.Name));
            }
            foreach (string duplicate in expressionNames.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key))
                result.AddError(T("Validation_DuplicateExpression", duplicate));
            foreach (string collision in parameterNames.Intersect(expressionNames, StringComparer.OrdinalIgnoreCase))
                result.AddError(T("Validation_NameCollision", collision));

            HashSet<string> reportedCycles = new(StringComparer.OrdinalIgnoreCase);
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name)))
            {
                if (!ExpressionDependencyGraph.TryFindCycle(expression.Name, expression.Expression ?? string.Empty, script.ScriptExpressions, out string cycle))
                    continue;

                string signature = string.Join("|", cycle.Split('→')
                    .Select(x => x.Trim())
                    .Where(x => x.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
                if (reportedCycles.Add(signature))
                    result.AddError(T("Validation_ExpressionCycle", cycle));
            }

            Dictionary<string, object> values = ParameterHelper.GetScriptValues(script.ScriptParameterInfos, script.ScriptExpressions);
            string cycleError = T("Error_ExpressionCycle");
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions)
            {
                if (expression == null || string.IsNullOrWhiteSpace(expression.ErrorMessage))
                    continue;
                if (string.Equals(expression.ErrorMessage, cycleError, StringComparison.Ordinal))
                    continue;
                result.AddError(T("Validation_ExpressionError", expression.Name, expression.ErrorMessage));
            }
            return values;
        }

        private static void ValidateCommandsAndTransforms(ScriptInfo script, ScriptValidationResult result)
        {
            List<string> commandIds = new();
            foreach (BaseCommand command in script.InputCommands)
            {
                if (command == null) { result.AddError(T("Validation_NullCommand")); continue; }
                if (string.IsNullOrWhiteSpace(command.Id)) result.AddError(T("Validation_CommandIdEmpty", command.Name));
                else
                {
                    commandIds.Add(command.Id);
                    if (!IsStableId(command.Id)) result.AddError(T("Validation_CommandIdInvalid", command.Id));
                }
                if (string.IsNullOrWhiteSpace(command.Name)) result.AddError(T("Validation_CommandNameEmpty", command.GetType().Name));
                if (!IsValidColor(command.Color)) result.AddError(T("Validation_CommandColorInvalid", command.Name, command.Color));
                command.Transforms ??= new List<BaseTransformCommand>();
                foreach (BaseTransformCommand transform in command.Transforms)
                {
                    if (transform == null) { result.AddError(T("Validation_NullTransform")); continue; }
                    if (string.IsNullOrWhiteSpace(transform.Name)) result.AddError(T("Validation_TransformNameEmpty"));
                }
            }
            foreach (string duplicate in commandIds.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key))
                result.AddError(T("Validation_DuplicateCommandId", duplicate));
        }

        private static void ValidateCommandReferences(ScriptInfo script, ScriptValidationResult result)
        {
            Dictionary<string, BaseCommand> commands = script.InputCommands
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Id))
                .GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            void Require(string owner, string id, Func<BaseCommand, bool> predicate = null)
            {
                if (string.IsNullOrWhiteSpace(id)) { result.AddError(T("Validation_ReferenceMissing", owner)); return; }
                if (!commands.TryGetValue(id, out BaseCommand value)) { result.AddError(T("Validation_ReferenceNotFound", owner, id)); return; }
                if (predicate != null && !predicate(value)) result.AddError(T("Validation_ReferenceIncompatible", owner, value.Name));
            }

            foreach (BaseCommand command in script.InputCommands.Where(x => x != null))
            {
                switch (command)
                {
                    case ExtrudeSolidCommand extrude:
                        Require(command.Name + ".Profile", extrude.ProfileId, x => x is ShapeCommand || x is LineCommand);
                        break;
                    case RevolutionSolidCommand revolve:
                        Require(command.Name + ".Profile", revolve.ProfileId, x => x is ShapeCommand || x is LineCommand);
                        break;
                    case SweepSolidCommand sweep:
                        Require(command.Name + ".Profile", sweep.ProfileId, x => x is ShapeCommand || x is LineCommand);
                        Require(command.Name + ".Path", sweep.PathId, x => x is LineCommand || x is HelixCurveCommand);
                        break;
                    case LoftSolidCommand loft:
                        foreach (string id in loft.SectionIds ?? new List<string>()) Require(command.Name + ".Sections", id, x => x is ShapeCommand || x is LineCommand);
                        break;
                    case BooleanSolidCommand boolean:
                        Require(command.Name + ".Target", boolean.TargetId, x => x is SolidCommand);
                        foreach (string id in boolean.ToolIds ?? new List<string>()) Require(command.Name + ".Tools", id, x => x is SolidCommand);
                        break;
                    case OffsetSolidCommand offset:
                        Require(command.Name + ".Target", offset.TargetId, x => x is SolidCommand);
                        break;
                    case ComboShapeCommand comboShape:
                        foreach (string id in comboShape.LineIds ?? new List<string>()) Require(command.Name + ".Lines", id, x => x is LineCommand);
                        break;
                    case GroupCommand group:
                        foreach (string id in group.CommandIds ?? new List<string>()) Require(command.Name + ".Members", id);
                        break;
                }
            }
        }

        private static void ValidateCommandDependencyCycles(ScriptInfo script, ScriptValidationResult result)
        {
            Dictionary<string, BaseCommand> commands = script.InputCommands
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Id))
                .GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            Dictionary<string, List<string>> edges = commands.Values.ToDictionary(
                x => x.Id,
                x => GetReferencedCommandIds(x).Where(id => commands.ContainsKey(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                StringComparer.OrdinalIgnoreCase);

            HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
            HashSet<string> active = new(StringComparer.OrdinalIgnoreCase);
            Stack<string> path = new();
            HashSet<string> reported = new(StringComparer.OrdinalIgnoreCase);

            void Visit(string id)
            {
                if (active.Contains(id))
                {
                    string[] chain = path.Reverse().SkipWhile(x => !string.Equals(x, id, StringComparison.OrdinalIgnoreCase))
                        .Concat(new[] { id }).ToArray();
                    string signature = string.Join("->", chain);
                    if (reported.Add(signature))
                    {
                        string names = string.Join(" -> ", chain.Select(x => commands.TryGetValue(x, out BaseCommand command) ? command.Name : x));
                        result.AddError(T("Validation_CommandCycle", names));
                    }
                    return;
                }
                if (!visited.Add(id)) return;

                active.Add(id);
                path.Push(id);
                foreach (string next in edges[id]) Visit(next);
                path.Pop();
                active.Remove(id);
            }

            foreach (string id in edges.Keys) Visit(id);
        }

        private static IEnumerable<string> GetReferencedCommandIds(BaseCommand command) =>
            command?.ReferencedCommandIds ?? Enumerable.Empty<string>();

        private static void ValidateValueReferences(
            ScriptInfo script,
            ScriptValidationResult result,
            Dictionary<string, object> values)
        {
            foreach (BaseCommand command in script.InputCommands.Where(x => x != null))
            {
                ValidateVisibilityExpression(command, command.Name, values, result);
                ValidateContractValueExpressions(command, command.Name, values, result);

                foreach (BaseTransformCommand transform in command.Transforms ?? new List<BaseTransformCommand>())
                {
                    if (transform != null)
                        ValidateContractValueExpressions(transform, command.Name + " / " + transform.Name, values, result);
                }
            }

            foreach (ScriptPlacementPoint placement in script.PlacementPoints ?? new List<ScriptPlacementPoint>())
            {
                if (placement?.Point == null)
                    continue;

                string ownerName = string.IsNullOrWhiteSpace(placement.Name)
                    ? nameof(ScriptPlacementPoint)
                    : placement.Name;
                ValidatePoint(placement.Point, ownerName + "." + nameof(ScriptPlacementPoint.Point), values, result);
            }
        }

        private static void ValidateVisibilityExpression(
            BaseCommand command,
            string ownerName,
            Dictionary<string, object> values,
            ScriptValidationResult result)
        {
            string text = command?.IsDraw;
            if (string.IsNullOrWhiteSpace(text))
                return;

            var evaluation = ExpressionEngine.Evaluate(text, values);
            if (!evaluation.Success)
            {
                result.AddError(T("Validation_ValueInvalid", ownerName, nameof(BaseCommand.IsDraw), evaluation.ErrorMessage));
                return;
            }

            if (!BooleanValueParser.TryParse(evaluation.RawValue, out _))
                result.AddError(T("Validation_ValueInvalid", ownerName, nameof(BaseCommand.IsDraw), T("Converter_InvalidBoolean", text)));
        }

        private static void ValidateContractValueExpressions(
            object instance,
            string ownerName,
            Dictionary<string, object> values,
            ScriptValidationResult result)
        {
            foreach (ScriptPropertyContract contract in GetValueContracts(instance))
            {
                object value = contract.Property.GetValue(instance);
                switch (value)
                {
                    case string text:
                        ValidateNumericExpression(
                            text,
                            ownerName,
                            contract.Property.Name,
                            contract.Property.GetCustomAttribute<NumericValueConstraintAttribute>(true),
                            values,
                            result);
                        break;
                    case PointString point:
                        ValidatePoint(point, ownerName + "." + contract.Property.Name, values, result);
                        break;
                    case IEnumerable<PointString> points:
                    {
                        int index = 0;
                        foreach (PointString item in points)
                        {
                            if (item != null)
                                ValidatePoint(item, $"{ownerName}.{contract.Property.Name}[{index}]", values, result);
                            index++;
                        }
                        break;
                    }
                    case Point2String point2:
                        ValidatePoint(point2, ownerName + "." + contract.Property.Name, values, result);
                        break;
                    case IEnumerable<Point2String> points2:
                    {
                        int index = 0;
                        foreach (Point2String item in points2)
                        {
                            if (item != null)
                                ValidatePoint(item, $"{ownerName}.{contract.Property.Name}[{index}]", values, result);
                            index++;
                        }
                        break;
                    }
                }
            }
        }

        private static IReadOnlyList<ScriptPropertyContract> GetValueContracts(object instance) =>
            instance switch
            {
                BaseCommand command => ScriptSerializationContract.GetCommand(command.GetType()).Values,
                BaseTransformCommand transform => ScriptSerializationContract.GetTransform(transform.GetType()).Values,
                _ => Array.Empty<ScriptPropertyContract>()
            };

        private static void ValidatePoint(
            PointString point,
            string ownerName,
            Dictionary<string, object> values,
            ScriptValidationResult result)
        {
            if (point == null)
                return;

            ValidateNumericExpression(point.X, ownerName, nameof(PointString.X), null, values, result);
            ValidateNumericExpression(point.Y, ownerName, nameof(PointString.Y), null, values, result);
            ValidateNumericExpression(point.Z, ownerName, nameof(PointString.Z), null, values, result);
        }

        private static void ValidatePoint(
            Point2String point,
            string ownerName,
            Dictionary<string, object> values,
            ScriptValidationResult result)
        {
            if (point == null)
                return;

            ValidateNumericExpression(point.X, ownerName, nameof(Point2String.X), null, values, result);
            ValidateNumericExpression(point.Y, ownerName, nameof(Point2String.Y), null, values, result);
        }

        private static void ValidateNumericExpression(
            string text,
            string ownerName,
            string memberName,
            NumericValueConstraintAttribute constraint,
            Dictionary<string, object> values,
            ScriptValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                result.AddError(T("Validation_ValueEmpty", ownerName, memberName));
                return;
            }

            var evaluation = ExpressionEngine.Evaluate(text, values);
            if (!evaluation.Success)
            {
                result.AddError(T("Validation_ValueInvalid", ownerName, memberName, evaluation.ErrorMessage));
                return;
            }

            if (!evaluation.TryGetDouble(out double numericValue))
            {
                result.AddError(T("Validation_ValueInvalid", ownerName, memberName, T("Validation_ValueMustBeNumeric")));
                return;
            }

            if (constraint == null)
                return;

            if (constraint.IntegerOnly && Math.Truncate(numericValue) != numericValue)
                result.AddError(T("Validation_ValueInvalid", ownerName, memberName, T("Validation_ValueMustBeInteger")));
            else if (numericValue < constraint.Minimum)
                result.AddError(T("Validation_ValueInvalid", ownerName, memberName, T("Validation_ValueMinimum", constraint.Minimum)));
        }

        private static bool IsStableId(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 32) return false;
            return Guid.TryParseExact(value, "N", out _);
        }

        private static bool IsValidColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return true;
            string text = value.Trim();
            if (text.Length != 7 || text[0] != '#') return false;
            return int.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _);
        }
    }
}
