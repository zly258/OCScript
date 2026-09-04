using ModelScript.Expressions;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ModelScript.Application.Services
{
    public sealed class ScriptReferenceUsage
    {
        public object Owner { get; init; }
        public string OwnerName { get; init; }
        public string PropertyName { get; init; }
        public string MemberName { get; init; }
        public int Count { get; init; }

        public override string ToString() => string.IsNullOrWhiteSpace(MemberName) ? OwnerName : OwnerName + " — " + MemberName;
    }

    /// <summary>Reports exactly which model objects keep a command, parameter, or expression referenced.</summary>
    public sealed class ScriptReferenceInspector
    {
        public static IReadOnlyList<ScriptReferenceUsage> FindCommandReferences(
            ScriptInfo script,
            string commandId,
            ISet<object> excludedOwners = null)
        {
            if (script == null || string.IsNullOrWhiteSpace(commandId))
                return Array.Empty<ScriptReferenceUsage>();

            List<ScriptReferenceUsage> result = new();
            foreach (BaseCommand owner in script.InputCommands ?? new List<BaseCommand>())
                AddCommandReferences(result, owner, commandId, excludedOwners);
            return Merge(result);
        }

        public static IReadOnlyList<ScriptReferenceUsage> FindValueReferences(
            ScriptInfo script,
            string valueName,
            ScriptExpressionInfo excludedExpression = null,
            ISet<object> excludedOwners = null)
        {
            if (script == null || string.IsNullOrWhiteSpace(valueName))
                return Array.Empty<ScriptReferenceUsage>();

            List<ScriptReferenceUsage> result = new();
            foreach (ScriptExpressionInfo expression in script.ScriptExpressions ?? new List<ScriptExpressionInfo>())
            {
                if (expression == null || ReferenceEquals(expression, excludedExpression) || IsExcluded(expression, excludedOwners))
                    continue;

                int count = ExpressionIdentifier.CountReferences(expression.Expression, valueName);
                if (count > 0)
                {
                    result.Add(new ScriptReferenceUsage
                    {
                        Owner = expression,
                        OwnerName = OwnerName(expression),
                        PropertyName = nameof(ScriptExpressionInfo.Expression),
                        MemberName = DisplayName(expression, nameof(ScriptExpressionInfo.Expression)),
                        Count = count
                    });
                }
            }

            foreach (BaseCommand owner in script.InputCommands ?? new List<BaseCommand>())
            {
                AddValueReferences(result, owner, valueName, excludedOwners);
                foreach (BaseTransformCommand transform in owner?.Transforms ?? new List<BaseTransformCommand>())
                    AddValueReferences(result, transform, valueName, excludedOwners);
            }

            foreach (ScriptPlacementPoint point in script.PlacementPoints ?? new List<ScriptPlacementPoint>())
            {
                if (point == null || IsExcluded(point, excludedOwners))
                    continue;

                int count = CountPoint(point.Point, valueName);
                if (count > 0)
                {
                    result.Add(new ScriptReferenceUsage
                    {
                        Owner = point,
                        OwnerName = OwnerName(point),
                        PropertyName = nameof(ScriptPlacementPoint.Point),
                        MemberName = DisplayName(point, nameof(ScriptPlacementPoint.Point)),
                        Count = count
                    });
                }
            }

            return Merge(result);
        }

        private static void AddCommandReferences(
            List<ScriptReferenceUsage> result,
            BaseCommand owner,
            string commandId,
            ISet<object> excludedOwners)
        {
            if (owner == null || IsExcluded(owner, excludedOwners))
                return;

            foreach (ScriptPropertyContract contract in ScriptSerializationContract.GetCommand(owner.GetType()).References)
            {
                int count = CountCommandId(contract.Property.GetValue(owner), commandId);
                if (count <= 0)
                    continue;

                result.Add(new ScriptReferenceUsage
                {
                    Owner = owner,
                    OwnerName = OwnerName(owner),
                    PropertyName = contract.Property.Name,
                    MemberName = DisplayName(owner, contract.Property.Name),
                    Count = count
                });
            }
        }

        private static int CountCommandId(object value, string commandId)
        {
            if (value is string single)
                return string.Equals(single, commandId, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            if (value is IEnumerable<string> many)
                return many.Count(x => string.Equals(x, commandId, StringComparison.OrdinalIgnoreCase));
            return 0;
        }

        private static void AddValueReferences(
            List<ScriptReferenceUsage> result,
            object owner,
            string valueName,
            ISet<object> excludedOwners)
        {
            if (owner == null || IsExcluded(owner, excludedOwners))
                return;

            if (owner is BaseCommand command)
            {
                int visibilityCount = ExpressionIdentifier.CountReferences(command.IsDraw, valueName);
                if (visibilityCount > 0)
                {
                    result.Add(new ScriptReferenceUsage
                    {
                        Owner = owner,
                        OwnerName = OwnerName(owner),
                        PropertyName = nameof(BaseCommand.IsDraw),
                        MemberName = DisplayName(owner, nameof(BaseCommand.IsDraw)),
                        Count = visibilityCount
                    });
                }
            }

            foreach (ScriptPropertyContract contract in GetValueContracts(owner))
            {
                int count = CountValue(contract.Property.GetValue(owner), valueName);
                if (count <= 0)
                    continue;

                result.Add(new ScriptReferenceUsage
                {
                    Owner = owner,
                    OwnerName = OwnerName(owner),
                    PropertyName = contract.Property.Name,
                    MemberName = DisplayName(owner, contract.Property.Name),
                    Count = count
                });
            }
        }

        private static IReadOnlyList<ScriptPropertyContract> GetValueContracts(object owner) =>
            owner switch
            {
                BaseCommand command => ScriptSerializationContract.GetCommand(command.GetType()).Values,
                BaseTransformCommand transform => ScriptSerializationContract.GetTransform(transform.GetType()).Values,
                _ => Array.Empty<ScriptPropertyContract>()
            };

        private static int CountValue(object value, string name) =>
            value switch
            {
                string text => ExpressionIdentifier.CountReferences(text, name),
                PointString point => CountPoint(point, name),
                Point2String point2 => CountPoint(point2, name),
                IEnumerable<PointString> points => points.Sum(x => CountPoint(x, name)),
                IEnumerable<Point2String> points2 => points2.Sum(x => CountPoint(x, name)),
                _ => 0
            };

        private static int CountPoint(PointString point, string name) => point == null ? 0 :
            ExpressionIdentifier.CountReferences(point.X, name) +
            ExpressionIdentifier.CountReferences(point.Y, name) +
            ExpressionIdentifier.CountReferences(point.Z, name);

        private static int CountPoint(Point2String point, string name) => point == null ? 0 :
            ExpressionIdentifier.CountReferences(point.X, name) +
            ExpressionIdentifier.CountReferences(point.Y, name);

        private static string OwnerName(object owner) => owner switch
        {
            BaseCommand command => string.IsNullOrWhiteSpace(command.Name) ? command.GetType().Name : command.Name,
            BaseTransformCommand transform => string.IsNullOrWhiteSpace(transform.Name) ? transform.GetType().Name : transform.Name,
            ScriptExpressionInfo expression => string.IsNullOrWhiteSpace(expression.Name) ? nameof(ScriptExpressionInfo) : expression.Name,
            ScriptPlacementPoint point => string.IsNullOrWhiteSpace(point.Name) ? nameof(ScriptPlacementPoint) : point.Name,
            _ => owner?.GetType().Name ?? string.Empty
        };

        private static string DisplayName(object owner, string propertyName)
        {
            if (owner == null || string.IsNullOrWhiteSpace(propertyName))
                return propertyName ?? string.Empty;

            PropertyDescriptor descriptor = TypeDescriptor.GetProperties(owner)[propertyName];
            return descriptor?.DisplayName ?? propertyName;
        }

        private static bool IsExcluded(object owner, ISet<object> excludedOwners) =>
            owner != null && excludedOwners != null && excludedOwners.Contains(owner);

        private static List<ScriptReferenceUsage> Merge(IEnumerable<ScriptReferenceUsage> values) =>
            (values ?? Enumerable.Empty<ScriptReferenceUsage>())
                .Where(x => x != null)
                .GroupBy(x => x, ReferenceUsageComparer.Instance)
                .Select(g =>
                {
                    ScriptReferenceUsage first = g.First();
                    return new ScriptReferenceUsage
                    {
                        Owner = first.Owner,
                        OwnerName = first.OwnerName,
                        PropertyName = first.PropertyName,
                        MemberName = first.MemberName,
                        Count = g.Sum(x => x.Count)
                    };
                })
                .OrderBy(x => x.OwnerName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.MemberName, StringComparer.OrdinalIgnoreCase)
                .ToList();

        private sealed class ReferenceUsageComparer : IEqualityComparer<ScriptReferenceUsage>
        {
            public static readonly ReferenceUsageComparer Instance = new();

            public bool Equals(ScriptReferenceUsage x, ScriptReferenceUsage y) =>
                ReferenceEquals(x?.Owner, y?.Owner) &&
                string.Equals(x?.PropertyName, y?.PropertyName, StringComparison.OrdinalIgnoreCase);

            public int GetHashCode(ScriptReferenceUsage value) => HashCode.Combine(
                value?.Owner == null ? 0 : RuntimeHelpers.GetHashCode(value.Owner),
                StringComparer.OrdinalIgnoreCase.GetHashCode(value?.PropertyName ?? string.Empty));
        }
    }
}
