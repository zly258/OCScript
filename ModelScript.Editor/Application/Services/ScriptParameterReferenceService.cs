using ModelScript.Expressions;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Keeps parameter/expression references synchronized when a value name changes.
    /// The persisted schema contract is the single source for command/transform value fields.
    /// </summary>
    public sealed class ScriptParameterReferenceService
    {
        public static int RenameParameterReferences(ScriptInfo script, string oldName, string newName)
        {
            if (script == null || string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName) ||
                string.Equals(oldName, newName, StringComparison.Ordinal))
            {
                return 0;
            }

            int count = 0;
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions ?? new List<ScriptExpressionInfo>())
            {
                if (expression == null) continue;
                expression.Expression = RenameText(expression.Expression, oldName, newName, ref count);
            }

            foreach (BaseCommand command in script.InputCommands ?? new List<BaseCommand>())
            {
                if (command == null) continue;
                command.IsDraw = RenameText(command.IsDraw, oldName, newName, ref count);
                count += RenameContractValues(command, oldName, newName);

                foreach (BaseTransformCommand transform in command.Transforms ?? new List<BaseTransformCommand>())
                    count += RenameContractValues(transform, oldName, newName);
            }

            foreach (ScriptPlacementPoint point in script.PlacementPoints ?? new List<ScriptPlacementPoint>())
                count += RenamePoint(point?.Point, oldName, newName);

            return count;
        }

        public static int CountReferences(ScriptInfo script, string name, ScriptExpressionInfo excludedExpression = null)
        {
            if (script == null || string.IsNullOrWhiteSpace(name))
                return 0;

            int count = 0;
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions ?? new List<ScriptExpressionInfo>())
            {
                if (expression == null || ReferenceEquals(expression, excludedExpression))
                    continue;

                count += ExpressionIdentifier.CountReferences(expression.Expression, name);
            }

            foreach (BaseCommand command in script.InputCommands ?? new List<BaseCommand>())
            {
                if (command == null) continue;
                count += ExpressionIdentifier.CountReferences(command.IsDraw, name);
                count += CountContractValues(command, name);

                foreach (BaseTransformCommand transform in command.Transforms ?? new List<BaseTransformCommand>())
                    count += CountContractValues(transform, name);
            }

            foreach (ScriptPlacementPoint point in script.PlacementPoints ?? new List<ScriptPlacementPoint>())
                count += CountPoint(point?.Point, name);

            return count;
        }

        private static int RenameContractValues(object target, string oldName, string newName)
        {
            if (target == null) return 0;

            int count = 0;
            foreach (ScriptPropertyContract contract in GetValueContracts(target))
            {
                object value = contract.Property.GetValue(target);
                switch (value)
                {
                    case string text:
                        int replacements = 0;
                        string updated = RenameText(text, oldName, newName, ref replacements);
                        if (replacements > 0)
                            contract.Property.SetValue(target, updated);
                        count += replacements;
                        break;
                    case PointString point:
                        count += RenamePoint(point, oldName, newName);
                        break;
                    case IEnumerable<PointString> points:
                        foreach (PointString item in points)
                            count += RenamePoint(item, oldName, newName);
                        break;
                    case Point2String point2:
                        count += RenamePoint(point2, oldName, newName);
                        break;
                    case IEnumerable<Point2String> points2:
                        foreach (Point2String item in points2)
                            count += RenamePoint(item, oldName, newName);
                        break;
                }
            }

            return count;
        }

        private static int CountContractValues(object target, string name)
        {
            if (target == null) return 0;

            int count = 0;
            foreach (ScriptPropertyContract contract in GetValueContracts(target))
            {
                object value = contract.Property.GetValue(target);
                switch (value)
                {
                    case string text:
                        count += ExpressionIdentifier.CountReferences(text, name);
                        break;
                    case PointString point:
                        count += CountPoint(point, name);
                        break;
                    case IEnumerable<PointString> points:
                        foreach (PointString item in points)
                            count += CountPoint(item, name);
                        break;
                    case Point2String point2:
                        count += CountPoint(point2, name);
                        break;
                    case IEnumerable<Point2String> points2:
                        foreach (Point2String item in points2)
                            count += CountPoint(item, name);
                        break;
                }
            }

            return count;
        }

        private static IReadOnlyList<ScriptPropertyContract> GetValueContracts(object target) =>
            target switch
            {
                BaseCommand command => ScriptSerializationContract.GetCommand(command.GetType()).Values,
                BaseTransformCommand transform => ScriptSerializationContract.GetTransform(transform.GetType()).Values,
                _ => Array.Empty<ScriptPropertyContract>()
            };

        private static int RenamePoint(PointString point, string oldName, string newName)
        {
            if (point == null) return 0;

            int count = 0;
            point.X = RenameText(point.X, oldName, newName, ref count);
            point.Y = RenameText(point.Y, oldName, newName, ref count);
            point.Z = RenameText(point.Z, oldName, newName, ref count);
            return count;
        }

        private static int RenamePoint(Point2String point, string oldName, string newName)
        {
            if (point == null) return 0;

            int count = 0;
            point.X = RenameText(point.X, oldName, newName, ref count);
            point.Y = RenameText(point.Y, oldName, newName, ref count);
            return count;
        }

        private static int CountPoint(PointString point, string name)
        {
            if (point == null) return 0;
            return ExpressionIdentifier.CountReferences(point.X, name)
                + ExpressionIdentifier.CountReferences(point.Y, name)
                + ExpressionIdentifier.CountReferences(point.Z, name);
        }

        private static int CountPoint(Point2String point, string name)
        {
            if (point == null) return 0;
            return ExpressionIdentifier.CountReferences(point.X, name)
                + ExpressionIdentifier.CountReferences(point.Y, name);
        }

        private static string RenameText(string text, string oldName, string newName, ref int count)
        {
            string updated = ExpressionIdentifier.ReplaceReferences(text, oldName, newName, out int replacements);
            count += replacements;
            return updated;
        }
    }
}
