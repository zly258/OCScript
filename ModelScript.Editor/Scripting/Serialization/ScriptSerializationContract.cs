using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ModelScript.Scripting.Serialization
{
    internal sealed class ScriptPropertyContract
    {
        public ScriptPropertyContract(Type ownerType, string jsonName, string propertyName)
        {
            ArgumentNullException.ThrowIfNull(ownerType);
            if (string.IsNullOrWhiteSpace(jsonName)) throw new ArgumentException("JSON field name is required.", nameof(jsonName));
            if (string.IsNullOrWhiteSpace(propertyName)) throw new ArgumentException("CLR property name is required.", nameof(propertyName));

            Property = ownerType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)
                ?? throw new InvalidOperationException($"Property '{ownerType.FullName}.{propertyName}' is not available for script persistence.");
            if (!Property.CanRead || !Property.CanWrite || Property.GetIndexParameters().Length != 0)
                throw new InvalidOperationException($"Property '{ownerType.FullName}.{propertyName}' must be a public readable/writable non-indexed property.");

            JsonName = jsonName;
        }

        public string JsonName { get; }
        public PropertyInfo Property { get; }
    }

    internal sealed class ScriptObjectContract
    {
        public ScriptObjectContract(
            IReadOnlyList<ScriptPropertyContract> values,
            IReadOnlyList<ScriptPropertyContract> references)
        {
            Values = values ?? Array.Empty<ScriptPropertyContract>();
            References = references ?? Array.Empty<ScriptPropertyContract>();
            EnsureUnique(Values, "value");
            EnsureUnique(References, "reference");

            HashSet<string> names = new(Values.Select(x => x.JsonName), StringComparer.Ordinal);
            foreach (ScriptPropertyContract reference in References)
            {
                if (!names.Add(reference.JsonName))
                    throw new InvalidOperationException($"Persisted field '{reference.JsonName}' is registered as both value and reference.");
            }
        }

        public IReadOnlyList<ScriptPropertyContract> Values { get; }
        public IReadOnlyList<ScriptPropertyContract> References { get; }

        private static void EnsureUnique(IEnumerable<ScriptPropertyContract> properties, string kind)
        {
            string duplicate = properties
                .GroupBy(x => x.JsonName, StringComparer.Ordinal)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .FirstOrDefault();
            if (duplicate != null)
                throw new InvalidOperationException($"Duplicate persisted {kind} field '{duplicate}'.");
        }
    }

    /// <summary>
    /// Explicit schema-v8 property whitelist. Public CLR properties are never persisted unless listed here.
    /// JSON names are stable persisted contract names and are intentionally independent from CLR property names.
    /// </summary>
    internal static class ScriptSerializationContract
    {
        private static readonly Dictionary<Type, ScriptObjectContract> CommandContracts =
            new Dictionary<Type, ScriptObjectContract>
            {
                [typeof(PointCommand)] = Command<PointCommand>(
                    Values(
                        V<PointCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<PointCommand>("x", nameof(PointCommand.X)),
                        V<PointCommand>("y", nameof(PointCommand.Y)))),
                [typeof(LineStringCommand)] = Command<LineStringCommand>(
                    Values(
                        V<LineStringCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<LineStringCommand>("points", nameof(LineStringCommand.Points)))),
                [typeof(SplineLineCommand)] = Command<SplineLineCommand>(
                    Values(
                        V<SplineLineCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<SplineLineCommand>("points", nameof(SplineLineCommand.Points)),
                        V<SplineLineCommand>("periodic", nameof(SplineLineCommand.Periodic)))),
                [typeof(ArcLineCommand)] = Command<ArcLineCommand>(
                    Values(
                        V<ArcLineCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<ArcLineCommand>("centerX", nameof(ArcLineCommand.CenterX)),
                        V<ArcLineCommand>("centerY", nameof(ArcLineCommand.CenterY)),
                        V<ArcLineCommand>("radius", nameof(ArcLineCommand.Radius)),
                        V<ArcLineCommand>("startAngle", nameof(ArcLineCommand.StartAngle)),
                        V<ArcLineCommand>("endAngle", nameof(ArcLineCommand.EndAngle)))),
                [typeof(EllipseArcLineCommand)] = Command<EllipseArcLineCommand>(
                    Values(
                        V<EllipseArcLineCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<EllipseArcLineCommand>("centerX", nameof(EllipseArcLineCommand.CenterX)),
                        V<EllipseArcLineCommand>("centerY", nameof(EllipseArcLineCommand.CenterY)),
                        V<EllipseArcLineCommand>("majorRadius", nameof(EllipseArcLineCommand.MajorRadius)),
                        V<EllipseArcLineCommand>("minorRadius", nameof(EllipseArcLineCommand.MinorRadius)),
                        V<EllipseArcLineCommand>("startAngle", nameof(EllipseArcLineCommand.StartAngle)),
                        V<EllipseArcLineCommand>("endAngle", nameof(EllipseArcLineCommand.EndAngle)))),
                [typeof(HelixCurveCommand)] = Command<HelixCurveCommand>(
                    Values(
                        V<HelixCurveCommand>("originX", nameof(HelixCurveCommand.OriginX)),
                        V<HelixCurveCommand>("originY", nameof(HelixCurveCommand.OriginY)),
                        V<HelixCurveCommand>("originZ", nameof(HelixCurveCommand.OriginZ)),
                        V<HelixCurveCommand>("radius", nameof(HelixCurveCommand.Radius)),
                        V<HelixCurveCommand>("pitch", nameof(HelixCurveCommand.Pitch)),
                        V<HelixCurveCommand>("turns", nameof(HelixCurveCommand.Turns)))),
                [typeof(RectangleShapeCommand)] = Command<RectangleShapeCommand>(
                    Values(
                        V<RectangleShapeCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<RectangleShapeCommand>("originX", nameof(RectangleShapeCommand.OriginX)),
                        V<RectangleShapeCommand>("originY", nameof(RectangleShapeCommand.OriginY)),
                        V<RectangleShapeCommand>("length", nameof(RectangleShapeCommand.Length)),
                        V<RectangleShapeCommand>("width", nameof(RectangleShapeCommand.Width)))),
                [typeof(CircleShapeCommand)] = Command<CircleShapeCommand>(
                    Values(
                        V<CircleShapeCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<CircleShapeCommand>("centerX", nameof(CircleShapeCommand.CenterX)),
                        V<CircleShapeCommand>("centerY", nameof(CircleShapeCommand.CenterY)),
                        V<CircleShapeCommand>("radius", nameof(CircleShapeCommand.Radius)))),
                [typeof(EllipseShapeCommand)] = Command<EllipseShapeCommand>(
                    Values(
                        V<EllipseShapeCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<EllipseShapeCommand>("centerX", nameof(EllipseShapeCommand.CenterX)),
                        V<EllipseShapeCommand>("centerY", nameof(EllipseShapeCommand.CenterY)),
                        V<EllipseShapeCommand>("majorRadius", nameof(EllipseShapeCommand.MajorRadius)),
                        V<EllipseShapeCommand>("minorRadius", nameof(EllipseShapeCommand.MinorRadius)))),
                [typeof(RegularPolygonShapeCommand)] = Command<RegularPolygonShapeCommand>(
                    Values(
                        V<RegularPolygonShapeCommand>("plane", nameof(PlanarCommand.Plane)),
                        V<RegularPolygonShapeCommand>("centerX", nameof(RegularPolygonShapeCommand.CenterX)),
                        V<RegularPolygonShapeCommand>("centerY", nameof(RegularPolygonShapeCommand.CenterY)),
                        V<RegularPolygonShapeCommand>("radius", nameof(RegularPolygonShapeCommand.Radius)),
                        V<RegularPolygonShapeCommand>("sideCount", nameof(RegularPolygonShapeCommand.SideCount)))),
                [typeof(ComboShapeCommand)] = Command<ComboShapeCommand>(
                    Values(V<ComboShapeCommand>("plane", nameof(PlanarCommand.Plane))),
                    References(R<ComboShapeCommand>("lineIds", nameof(ComboShapeCommand.LineIds)))),
                [typeof(BoxSolidCommand)] = Primitive<BoxSolidCommand>(
                    V<BoxSolidCommand>("length", nameof(BoxSolidCommand.Length)),
                    V<BoxSolidCommand>("width", nameof(BoxSolidCommand.Width)),
                    V<BoxSolidCommand>("height", nameof(BoxSolidCommand.Height))),
                [typeof(CylinderSolidCommand)] = Primitive<CylinderSolidCommand>(
                    V<CylinderSolidCommand>("radius", nameof(CylinderSolidCommand.Radius)),
                    V<CylinderSolidCommand>("height", nameof(CylinderSolidCommand.Height))),
                [typeof(TubeSolidCommand)] = Primitive<TubeSolidCommand>(
                    V<TubeSolidCommand>("outerRadius", nameof(TubeSolidCommand.OuterRadius)),
                    V<TubeSolidCommand>("innerRadius", nameof(TubeSolidCommand.InnerRadius)),
                    V<TubeSolidCommand>("height", nameof(TubeSolidCommand.Height))),
                [typeof(ConeSolidCommand)] = Primitive<ConeSolidCommand>(
                    V<ConeSolidCommand>("baseRadius", nameof(ConeSolidCommand.BaseRadius)),
                    V<ConeSolidCommand>("topRadius", nameof(ConeSolidCommand.TopRadius)),
                    V<ConeSolidCommand>("height", nameof(ConeSolidCommand.Height))),
                [typeof(SphereSolidCommand)] = Primitive<SphereSolidCommand>(
                    V<SphereSolidCommand>("radius", nameof(SphereSolidCommand.Radius))),
                [typeof(EllipsoidSolidCommand)] = Primitive<EllipsoidSolidCommand>(
                    V<EllipsoidSolidCommand>("radiusX", nameof(EllipsoidSolidCommand.RadiusX)),
                    V<EllipsoidSolidCommand>("radiusY", nameof(EllipsoidSolidCommand.RadiusY)),
                    V<EllipsoidSolidCommand>("radiusZ", nameof(EllipsoidSolidCommand.RadiusZ))),
                [typeof(TorusSolidCommand)] = Primitive<TorusSolidCommand>(
                    V<TorusSolidCommand>("majorRadius", nameof(TorusSolidCommand.MajorRadius)),
                    V<TorusSolidCommand>("minorRadius", nameof(TorusSolidCommand.MinorRadius)),
                    V<TorusSolidCommand>("sweepAngle", nameof(TorusSolidCommand.SweepAngle))),
                [typeof(WedgeSolidCommand)] = Primitive<WedgeSolidCommand>(
                    V<WedgeSolidCommand>("dx", nameof(WedgeSolidCommand.Dx)),
                    V<WedgeSolidCommand>("dy", nameof(WedgeSolidCommand.Dy)),
                    V<WedgeSolidCommand>("dz", nameof(WedgeSolidCommand.Dz)),
                    V<WedgeSolidCommand>("ltx", nameof(WedgeSolidCommand.Ltx))),
                [typeof(OffsetSolidCommand)] = Command<OffsetSolidCommand>(
                    Values(
                        V<OffsetSolidCommand>("offset", nameof(OffsetSolidCommand.Offset)),
                        V<OffsetSolidCommand>("tolerance", nameof(OffsetSolidCommand.Tolerance))),
                    References(R<OffsetSolidCommand>("targetId", nameof(OffsetSolidCommand.TargetId)))),
                [typeof(ExtrudeSolidCommand)] = Command<ExtrudeSolidCommand>(
                    Values(
                        V<ExtrudeSolidCommand>("vecX", nameof(ExtrudeSolidCommand.VecX)),
                        V<ExtrudeSolidCommand>("vecY", nameof(ExtrudeSolidCommand.VecY)),
                        V<ExtrudeSolidCommand>("vecZ", nameof(ExtrudeSolidCommand.VecZ)),
                        V<ExtrudeSolidCommand>("isSmartSolid", nameof(ExtrudeSolidCommand.IsSmartSolid))),
                    References(R<ExtrudeSolidCommand>("profileId", nameof(ExtrudeSolidCommand.ProfileId)))),
                [typeof(RevolutionSolidCommand)] = Command<RevolutionSolidCommand>(
                    Values(
                        V<RevolutionSolidCommand>("axisX", nameof(RevolutionSolidCommand.AxisX)),
                        V<RevolutionSolidCommand>("axisY", nameof(RevolutionSolidCommand.AxisY)),
                        V<RevolutionSolidCommand>("axisZ", nameof(RevolutionSolidCommand.AxisZ)),
                        V<RevolutionSolidCommand>("sweep", nameof(RevolutionSolidCommand.Sweep)),
                        V<RevolutionSolidCommand>("isSmartSolid", nameof(RevolutionSolidCommand.IsSmartSolid))),
                    References(R<RevolutionSolidCommand>("profileId", nameof(RevolutionSolidCommand.ProfileId)))),
                [typeof(SweepSolidCommand)] = Command<SweepSolidCommand>(
                    Array.Empty<ScriptPropertyContract>(),
                    References(
                        R<SweepSolidCommand>("profileId", nameof(SweepSolidCommand.ProfileId)),
                        R<SweepSolidCommand>("pathId", nameof(SweepSolidCommand.PathId)))),
                [typeof(LoftSolidCommand)] = Command<LoftSolidCommand>(
                    Array.Empty<ScriptPropertyContract>(),
                    References(R<LoftSolidCommand>("sectionIds", nameof(LoftSolidCommand.SectionIds)))),
                [typeof(BooleanSolidCommand)] = Command<BooleanSolidCommand>(
                    Values(V<BooleanSolidCommand>("booleanType", nameof(BooleanSolidCommand.BooleanType))),
                    References(
                        R<BooleanSolidCommand>("targetId", nameof(BooleanSolidCommand.TargetId)),
                        R<BooleanSolidCommand>("toolIds", nameof(BooleanSolidCommand.ToolIds)))),
                [typeof(GroupCommand)] = Command<GroupCommand>(
                    Array.Empty<ScriptPropertyContract>(),
                    References(R<GroupCommand>("commandIds", nameof(GroupCommand.CommandIds))))
            };

        private static readonly Dictionary<Type, ScriptObjectContract> TransformContracts =
            new Dictionary<Type, ScriptObjectContract>
            {
                [typeof(MoveCommand)] = Transform<MoveCommand>(
                    V<MoveCommand>("vecX", nameof(MoveCommand.VecX)),
                    V<MoveCommand>("vecY", nameof(MoveCommand.VecY)),
                    V<MoveCommand>("vecZ", nameof(MoveCommand.VecZ))),
                [typeof(RotateCommand)] = Transform<RotateCommand>(
                    V<RotateCommand>("baseX", nameof(RotateCommand.BaseX)),
                    V<RotateCommand>("baseY", nameof(RotateCommand.BaseY)),
                    V<RotateCommand>("baseZ", nameof(RotateCommand.BaseZ)),
                    V<RotateCommand>("vecX", nameof(RotateCommand.VecX)),
                    V<RotateCommand>("vecY", nameof(RotateCommand.VecY)),
                    V<RotateCommand>("vecZ", nameof(RotateCommand.VecZ))),
                [typeof(ScaleCommand)] = Transform<ScaleCommand>(
                    V<ScaleCommand>("centerX", nameof(ScaleCommand.CenterX)),
                    V<ScaleCommand>("centerY", nameof(ScaleCommand.CenterY)),
                    V<ScaleCommand>("centerZ", nameof(ScaleCommand.CenterZ)),
                    V<ScaleCommand>("factorX", nameof(ScaleCommand.FactorX)),
                    V<ScaleCommand>("factorY", nameof(ScaleCommand.FactorY)),
                    V<ScaleCommand>("factorZ", nameof(ScaleCommand.FactorZ))),
                [typeof(MirrorCommand)] = Transform<MirrorCommand>(
                    V<MirrorCommand>("pointStr1", nameof(MirrorCommand.PointStr1)),
                    V<MirrorCommand>("pointStr2", nameof(MirrorCommand.PointStr2)),
                    V<MirrorCommand>("isCopy", nameof(MirrorCommand.IsCopy))),
                [typeof(LineArrayCommand)] = Transform<LineArrayCommand>(
                    V<LineArrayCommand>("vecX", nameof(LineArrayCommand.VecX)),
                    V<LineArrayCommand>("vecY", nameof(LineArrayCommand.VecY)),
                    V<LineArrayCommand>("vecZ", nameof(LineArrayCommand.VecZ)),
                    V<LineArrayCommand>("arrayNumber", nameof(LineArrayCommand.ArrayNumber))),
                [typeof(RectangleArrayCommand)] = Transform<RectangleArrayCommand>(
                    V<RectangleArrayCommand>("arraySpaceX", nameof(RectangleArrayCommand.ArraySpaceX)),
                    V<RectangleArrayCommand>("arraySpaceY", nameof(RectangleArrayCommand.ArraySpaceY)),
                    V<RectangleArrayCommand>("arrayNumberX", nameof(RectangleArrayCommand.ArrayNumberX)),
                    V<RectangleArrayCommand>("arrayNumberY", nameof(RectangleArrayCommand.ArrayNumberY))),
                [typeof(CircleArrayCommand)] = Transform<CircleArrayCommand>(
                    V<CircleArrayCommand>("originX", nameof(CircleArrayCommand.OriginX)),
                    V<CircleArrayCommand>("originY", nameof(CircleArrayCommand.OriginY)),
                    V<CircleArrayCommand>("originZ", nameof(CircleArrayCommand.OriginZ)),
                    V<CircleArrayCommand>("axis", nameof(CircleArrayCommand.Axis)),
                    V<CircleArrayCommand>("angle", nameof(CircleArrayCommand.Angle)),
                    V<CircleArrayCommand>("arrayNumber", nameof(CircleArrayCommand.ArrayNumber))),
                [typeof(DiscreteArrayCommand)] = Transform<DiscreteArrayCommand>(
                    V<DiscreteArrayCommand>("offsets", nameof(DiscreteArrayCommand.Offsets))),
                [typeof(FilletCommand)] = Transform<FilletCommand>(
                    V<FilletCommand>("allEdges", nameof(EdgeFeatureTransformCommand.AllEdges)),
                    V<FilletCommand>("edgeReferences", nameof(EdgeFeatureTransformCommand.EdgeReferences)),
                    V<FilletCommand>("radius", nameof(FilletCommand.Radius))),
                [typeof(ChamferCommand)] = Transform<ChamferCommand>(
                    V<ChamferCommand>("allEdges", nameof(EdgeFeatureTransformCommand.AllEdges)),
                    V<ChamferCommand>("edgeReferences", nameof(EdgeFeatureTransformCommand.EdgeReferences)),
                    V<ChamferCommand>("distance", nameof(ChamferCommand.Distance)))
            };

        public static ScriptObjectContract GetCommand(Type type) =>
            type != null && CommandContracts.TryGetValue(type, out ScriptObjectContract contract)
                ? contract
                : throw new InvalidOperationException($"No schema-v8 persistence contract is registered for command '{type?.FullName ?? "<null>"}'.");

        public static ScriptObjectContract GetTransform(Type type) =>
            type != null && TransformContracts.TryGetValue(type, out ScriptObjectContract contract)
                ? contract
                : throw new InvalidOperationException($"No schema-v8 persistence contract is registered for transform '{type?.FullName ?? "<null>"}'.");

        public static IEnumerable<string> GetCommandReferenceIds(BaseCommand command)
        {
            if (command == null)
                yield break;

            foreach (ScriptPropertyContract reference in GetCommand(command.GetType()).References)
            {
                object value = reference.Property.GetValue(command);
                if (value is string id)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        yield return id;
                    continue;
                }

                if (value is IEnumerable<string> ids)
                {
                    foreach (string item in ids)
                        if (!string.IsNullOrWhiteSpace(item))
                            yield return item;
                }
            }
        }

        private static ScriptObjectContract Primitive<T>(params ScriptPropertyContract[] own) where T : PrimitiveSolidCommand
        {
            List<ScriptPropertyContract> values = new()
            {
                V<T>("originX", nameof(PrimitiveSolidCommand.OriginX)),
                V<T>("originY", nameof(PrimitiveSolidCommand.OriginY)),
                V<T>("originZ", nameof(PrimitiveSolidCommand.OriginZ))
            };
            values.AddRange(own);
            return Command<T>(values);
        }

        private static ScriptObjectContract Command<T>(
            IReadOnlyList<ScriptPropertyContract> values,
            IReadOnlyList<ScriptPropertyContract> references = null) where T : BaseCommand =>
            new(values, references ?? Array.Empty<ScriptPropertyContract>());

        private static ScriptObjectContract Transform<T>(params ScriptPropertyContract[] values) where T : BaseTransformCommand =>
            new(values, Array.Empty<ScriptPropertyContract>());

        private static ScriptPropertyContract[] Values(params ScriptPropertyContract[] values) => values;
        private static ScriptPropertyContract[] References(params ScriptPropertyContract[] values) => values;

        private static ScriptPropertyContract V<T>(string jsonName, string propertyName) =>
            new(typeof(T), jsonName, propertyName);

        private static ScriptPropertyContract R<T>(string jsonName, string propertyName) =>
            new(typeof(T), jsonName, propertyName);
    }
}
