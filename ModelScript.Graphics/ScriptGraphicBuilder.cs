using ModelScript.Localization;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Graphics
{
    /// <summary>
    /// Builds the public ModelScript command surface into kernel-neutral geometry.
    /// Command-local transforms are applied in list order so downstream command references see the final result.
    /// </summary>
    public sealed class ScriptGraphicBuilder
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        public IReadOnlyList<IGraphicEntity> CreateGraphics(BaseCommand command, IGraphicRuntime runtime, GraphicBuildContext context = null)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentNullException.ThrowIfNull(runtime);
            context ??= new GraphicBuildContext();
            if (context.Cache.TryGetValue(command, out IReadOnlyList<IGraphicEntity> cached)) return cached;

            IReadOnlyList<IGraphicEntity> result = CreateGraphicsCore(command, runtime, context);
            result = ApplyCommandTransforms(command, result, runtime);
            context.Cache[command] = result;
            return result;
        }

        private IReadOnlyList<IGraphicEntity> CreateGraphicsCore(BaseCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            if (command is PointCommand point)
                return Single(runtime.CreatePoint(MapPoint(point.Plane, E(point.X, point), E(point.Y, point))));
            if (command is LineStringCommand polyline)
                return Single(runtime.CreatePolyline(EvaluatePoints(polyline.Points, polyline), false));
            if (command is SplineLineCommand spline)
                return Single(runtime.CreateSpline(EvaluatePoints(spline.Points, spline), spline.Periodic));
            if (command is ArcLineCommand arc)
                return Single(BuildPlanarEllipse(runtime, arc, E(arc.CenterX, arc), E(arc.CenterY, arc), E(arc.Radius, arc), E(arc.Radius, arc), E(arc.StartAngle, arc), E(arc.EndAngle, arc) - E(arc.StartAngle, arc), false));
            if (command is EllipseArcLineCommand ellipseArc)
                return Single(BuildPlanarEllipse(runtime, ellipseArc, E(ellipseArc.CenterX, ellipseArc), E(ellipseArc.CenterY, ellipseArc), E(ellipseArc.MajorRadius, ellipseArc), E(ellipseArc.MinorRadius, ellipseArc), E(ellipseArc.StartAngle, ellipseArc), E(ellipseArc.EndAngle, ellipseArc) - E(ellipseArc.StartAngle, ellipseArc), false));
            if (command is HelixCurveCommand helix)
            {
                IGraphicEntity entity = runtime.CreateHelix(E(helix.Radius, helix), E(helix.Pitch, helix), E(helix.Turns, helix));
                GraphicVector3D offset = new(E(helix.OriginX, helix), E(helix.OriginY, helix), E(helix.OriginZ, helix));
                if (Math.Abs(offset.X) > 1e-9 || Math.Abs(offset.Y) > 1e-9 || Math.Abs(offset.Z) > 1e-9)
                    entity = runtime.Translate(entity, offset);
                return Single(entity);
            }
            if (command is GroupCommand group)
                return BuildGroup(group, runtime, context);
            if (command is ShapeCommand shape)
                return Single(BuildShape(shape, runtime, context));

            IGraphicEntity solid;
            if (command is BooleanSolidCommand boolean) solid = BuildBoolean(boolean, runtime, context);
            else if (command is BoxSolidCommand box) solid = runtime.CreateBox(E(box.Length, box), E(box.Width, box), E(box.Height, box));
            else if (command is CylinderSolidCommand cylinder) solid = runtime.CreateCylinder(E(cylinder.Radius, cylinder), 0, E(cylinder.Height, cylinder), 360);
            else if (command is TubeSolidCommand tube) solid = runtime.CreateCylinder(E(tube.OuterRadius, tube), E(tube.InnerRadius, tube), E(tube.Height, tube), 360);
            else if (command is ConeSolidCommand cone) solid = runtime.CreateCone(E(cone.BaseRadius, cone), E(cone.TopRadius, cone), E(cone.Height, cone));
            else if (command is SphereSolidCommand sphere) solid = runtime.CreateSphere(E(sphere.Radius, sphere));
            else if (command is EllipsoidSolidCommand ellipsoid) solid = runtime.CreateEllipsoid(E(ellipsoid.RadiusX, ellipsoid), E(ellipsoid.RadiusY, ellipsoid), E(ellipsoid.RadiusZ, ellipsoid));
            else if (command is TorusSolidCommand torus) solid = runtime.CreateTorus(E(torus.MajorRadius, torus), E(torus.MinorRadius, torus), string.IsNullOrWhiteSpace(torus.SweepAngle) ? 360 : E(torus.SweepAngle, torus));
            else if (command is WedgeSolidCommand wedge) solid = runtime.CreateWedge(E(wedge.Dx, wedge), E(wedge.Dy, wedge), E(wedge.Dz, wedge), E(wedge.Ltx, wedge));
            else if (command is OffsetSolidCommand offset) solid = BuildOffset(offset, runtime, context);
            else if (command is ExtrudeSolidCommand extrude) solid = BuildExtrude(extrude, runtime, context);
            else if (command is RevolutionSolidCommand revolve) solid = BuildRevolve(revolve, runtime, context);
            else if (command is SweepSolidCommand sweep) solid = BuildSweep(sweep, runtime, context);
            else if (command is LoftSolidCommand loft) solid = BuildLoft(loft, runtime, context);
            else throw new NotSupportedException(T("Graphics_UnsupportedCommand", command.GetType().FullName));

            if (command is PrimitiveSolidCommand primitive)
                solid = PlaceSolid(solid, primitive, runtime);
            return Single(solid);
        }

        private List<IGraphicEntity> BuildGroup(GroupCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            List<IGraphicEntity> result = new();
            foreach (string id in command.CommandIds ?? new List<string>())
            {
                BaseCommand child = Resolve(command, id, context);
                if (child != null) result.AddRange(CreateGraphics(child, runtime, context));
            }
            return result;
        }

        private IGraphicEntity BuildShape(ShapeCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            if (command is RectangleShapeCommand rectangle)
            {
                double x = E(rectangle.OriginX, rectangle), y = E(rectangle.OriginY, rectangle);
                double l = E(rectangle.Length, rectangle), w = E(rectangle.Width, rectangle);
                return runtime.CreatePolyline(new[]
                {
                    MapPoint(rectangle.Plane, x, y), MapPoint(rectangle.Plane, x + l, y),
                    MapPoint(rectangle.Plane, x + l, y + w), MapPoint(rectangle.Plane, x, y + w)
                }, true);
            }
            if (command is CircleShapeCommand circle)
                return BuildPlanarEllipse(runtime, circle, E(circle.CenterX, circle), E(circle.CenterY, circle), E(circle.Radius, circle), E(circle.Radius, circle), 0, 360, true);
            if (command is EllipseShapeCommand ellipse)
                return BuildPlanarEllipse(runtime, ellipse, E(ellipse.CenterX, ellipse), E(ellipse.CenterY, ellipse), E(ellipse.MajorRadius, ellipse), E(ellipse.MinorRadius, ellipse), 0, 360, true);
            if (command is RegularPolygonShapeCommand polygon)
            {
                int sides = GraphicExpressionEvaluator.EvaluateInteger(polygon.SideCount, polygon, 3);
                return runtime.CreatePolyline(BuildRegularPolygon(polygon.Plane, E(polygon.CenterX, polygon), E(polygon.CenterY, polygon), E(polygon.Radius, polygon), sides), true);
            }
            if (command is ComboShapeCommand combo)
            {
                List<IGraphicEntity> curves = new();
                foreach (string id in combo.LineIds ?? new List<string>())
                {
                    BaseCommand child = Resolve(combo, id, context);
                    if (child != null) curves.AddRange(CreateGraphics(child, runtime, context));
                }
                if (curves.Count == 0) throw new InvalidOperationException(T("Graphics_ComboNoCurves"));
                return runtime.CreateCurveSet(curves);
            }
            throw new NotSupportedException(T("Graphics_UnsupportedProfile", command.GetType().Name));
        }

        private static IGraphicEntity BuildPlanarEllipse(IGraphicRuntime runtime, PlanarCommand owner, double cx, double cy, double rx, double ry, double start, double sweep, bool closed)
        {
            IGraphicEntity entity = runtime.CreateEllipse(new GraphicPoint3D(0, 0, 0), rx, ry, start, sweep, closed);
            entity = OrientPlanarEntity(entity, owner.Plane, runtime);
            GraphicPoint3D center = MapPoint(owner.Plane, cx, cy);
            if (Math.Abs(center.X) > 1e-12 || Math.Abs(center.Y) > 1e-12 || Math.Abs(center.Z) > 1e-12)
                entity = runtime.Translate(entity, new GraphicVector3D(center.X, center.Y, center.Z));
            return entity;
        }

        private static IGraphicEntity OrientPlanarEntity(IGraphicEntity entity, SketchPlaneEnum plane, IGraphicRuntime runtime) => plane switch
        {
            SketchPlaneEnum.YOZ => runtime.Rotate(entity, new GraphicPoint3D(0, 0, 0), new GraphicVector3D(1, 1, 1), 120),
            SketchPlaneEnum.XOZ => runtime.Rotate(entity, new GraphicPoint3D(0, 0, 0), new GraphicVector3D(1, 0, 0), 90),
            _ => entity
        };

        private IGraphicEntity BuildExtrude(ExtrudeSolidCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            BaseCommand profileCommand = Resolve(command, command.ProfileId, context)
                ?? throw new InvalidOperationException(T("Graphics_ExtrudeProfileMissing", command.ProfileId));
            IReadOnlyList<IGraphicEntity> profileEntities = CreateGraphics(profileCommand, runtime, context);
            IGraphicEntity profile = profileEntities.Count > 0
                ? profileEntities[0]
                : throw new InvalidOperationException(T("Graphics_ExtrudeProfileEmpty"));
            return runtime.Extrude(profile, new GraphicVector3D(E(command.VecX, command), E(command.VecY, command), E(command.VecZ, command)), command.IsSmartSolid);
        }

        private IGraphicEntity BuildRevolve(RevolutionSolidCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            BaseCommand profileCommand = Resolve(command, command.ProfileId, context)
                ?? throw new InvalidOperationException(T("Graphics_RevolveProfileMissing", command.ProfileId));
            IReadOnlyList<IGraphicEntity> profileEntities = CreateGraphics(profileCommand, runtime, context);
            IGraphicEntity profile = profileEntities.Count > 0
                ? profileEntities[0]
                : throw new InvalidOperationException(T("Graphics_RevolveProfileEmpty"));
            return runtime.Revolve(profile, new GraphicVector3D(E(command.AxisX, command), E(command.AxisY, command), E(command.AxisZ, command)), E(command.Sweep, command), command.IsSmartSolid);
        }

        private IGraphicEntity BuildSweep(SweepSolidCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            BaseCommand profileCommand = Resolve(command, command.ProfileId, context)
                ?? throw new InvalidOperationException(T("Graphics_SweepProfileMissing", command.ProfileId));
            BaseCommand pathCommand = Resolve(command, command.PathId, context)
                ?? throw new InvalidOperationException(T("Graphics_SweepPathMissing", command.PathId));
            IReadOnlyList<IGraphicEntity> profileEntities = CreateGraphics(profileCommand, runtime, context);
            IGraphicEntity profile = profileEntities.Count > 0
                ? profileEntities[0]
                : throw new InvalidOperationException(T("Graphics_SweepProfileEmpty"));
            IReadOnlyList<IGraphicEntity> pathEntities = CreateGraphics(pathCommand, runtime, context);
            IGraphicEntity path = pathEntities.Count > 0
                ? pathEntities[0]
                : throw new InvalidOperationException(T("Graphics_SweepPathEmpty"));
            return runtime.Sweep(profile, path, true);
        }

        private IGraphicEntity BuildLoft(LoftSolidCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            List<IGraphicEntity> sections = new();
            foreach (string id in command.SectionIds ?? new List<string>())
            {
                BaseCommand child = Resolve(command, id, context);
                if (child == null)
                    continue;
                IReadOnlyList<IGraphicEntity> childEntities = CreateGraphics(child, runtime, context);
                if (childEntities.Count > 0)
                    sections.Add(childEntities[0]);
            }
            if (sections.Count < 2) throw new InvalidOperationException(T("Graphics_LoftSectionsRequired"));
            return runtime.Loft(sections, true);
        }

        private IGraphicEntity BuildBoolean(BooleanSolidCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            BaseCommand target = Resolve(command, command.TargetId, context)
                ?? throw new InvalidOperationException(T("Graphics_BooleanTargetMissing", command.TargetId));
            List<IGraphicEntity> targetEntities = CreateGraphics(target, runtime, context).ToList();
            if (targetEntities.Count == 0) throw new InvalidOperationException(T("Graphics_BooleanTargetEmpty"));
            IGraphicEntity result = targetEntities[0];
            foreach (string id in command.ToolIds ?? new List<string>())
            {
                BaseCommand tool = Resolve(command, id, context)
                    ?? throw new InvalidOperationException(T("Graphics_BooleanToolMissing", id));
                foreach (IGraphicEntity toolEntity in CreateGraphics(tool, runtime, context))
                    result = runtime.ApplyBoolean(result, toolEntity, command.BooleanType.ToString());
            }
            return result;
        }

        private IGraphicEntity BuildOffset(OffsetSolidCommand command, IGraphicRuntime runtime, GraphicBuildContext context)
        {
            BaseCommand target = Resolve(command, command.TargetId, context)
                ?? throw new InvalidOperationException(T("Graphics_SolidNotFound", command.TargetId));
            List<IGraphicEntity> targetEntities = CreateGraphics(target, runtime, context).ToList();
            if (targetEntities.Count == 0) throw new InvalidOperationException(T("Graphics_SolidNotFound", command.TargetId));
            double offset = E(command.Offset, command);
            double tol = string.IsNullOrWhiteSpace(command.Tolerance) ? 1e-4 : E(command.Tolerance, command);
            return runtime.OffsetSolid(targetEntities[0], offset, tol);
        }

        private static IGraphicEntity PlaceSolid(IGraphicEntity entity, PrimitiveSolidCommand command, IGraphicRuntime runtime)
        {
            GraphicVector3D offset = new(E(command.OriginX, command), E(command.OriginY, command), E(command.OriginZ, command));
            if (Math.Abs(offset.X) <= 1e-12 && Math.Abs(offset.Y) <= 1e-12 && Math.Abs(offset.Z) <= 1e-12) return entity;
            return runtime.Translate(entity, offset);
        }

        public static IReadOnlyList<IGraphicEntity> ApplyCommandTransforms(BaseCommand command, IReadOnlyList<IGraphicEntity> source, IGraphicRuntime runtime)
        {
            IReadOnlyList<IGraphicEntity> current = source ?? Array.Empty<IGraphicEntity>();
            foreach (BaseTransformCommand transform in command?.Transforms ?? new List<BaseTransformCommand>())
            {
                if (transform != null) current = ApplyTransform(transform, current, runtime);
            }
            return current;
        }

        private static IReadOnlyList<IGraphicEntity> ApplyTransform(BaseTransformCommand transform, IReadOnlyList<IGraphicEntity> source, IGraphicRuntime runtime)
        {
            if (source == null || source.Count == 0) return Array.Empty<IGraphicEntity>();
            List<IGraphicEntity> current = source.ToList();

            if (transform is MoveCommand move)
                return current.Select(x => runtime.Translate(x, new GraphicVector3D(ET(move.VecX, move), ET(move.VecY, move), ET(move.VecZ, move)))).ToList();

            if (transform is RotateCommand rotate)
            {
                GraphicPoint3D basePoint = new(ET(rotate.BaseX, rotate), ET(rotate.BaseY, rotate), ET(rotate.BaseZ, rotate));
                double ax = ET(rotate.VecX, rotate), ay = ET(rotate.VecY, rotate), az = ET(rotate.VecZ, rotate);
                IEnumerable<IGraphicEntity> result = current;
                if (Math.Abs(ax) > 1e-12) result = result.Select(x => runtime.Rotate(x, basePoint, new GraphicVector3D(1, 0, 0), ax)).ToList();
                if (Math.Abs(ay) > 1e-12) result = result.Select(x => runtime.Rotate(x, basePoint, new GraphicVector3D(0, 1, 0), ay)).ToList();
                if (Math.Abs(az) > 1e-12) result = result.Select(x => runtime.Rotate(x, basePoint, new GraphicVector3D(0, 0, 1), az)).ToList();
                return result.ToList();
            }

            if (transform is ScaleCommand scale)
            {
                GraphicPoint3D center = new(ET(scale.CenterX, scale), ET(scale.CenterY, scale), ET(scale.CenterZ, scale));
                double factorX = ET(scale.FactorX, scale);
                double factorY = ET(scale.FactorY, scale);
                double factorZ = ET(scale.FactorZ, scale);
                if (Math.Abs(factorX - 1d) <= 1e-12 &&
                    Math.Abs(factorY - 1d) <= 1e-12 &&
                    Math.Abs(factorZ - 1d) <= 1e-12)
                {
                    return current;
                }
                return current.Select(x => runtime.Scale(x, center, factorX, factorY, factorZ)).ToList();
            }

            if (transform is MirrorCommand mirror)
            {
                GraphicPoint3D p1 = EvaluatePoint3(mirror.PointStr1, mirror);
                GraphicPoint3D p2 = EvaluatePoint3(mirror.PointStr2, mirror);
                GraphicVector3D direction = new(p2.X - p1.X, p2.Y - p1.Y, p2.Z - p1.Z);
                GraphicVector3D normal = Math.Abs(direction.X) + Math.Abs(direction.Y) > 1e-12
                    ? new GraphicVector3D(-direction.Y, direction.X, 0)
                    : new GraphicVector3D(1, 0, 0);
                List<IGraphicEntity> mirrored = current.Select(x => runtime.MirrorPlane(x, p1, normal)).ToList();
                return mirror.IsCopy ? current.Concat(mirrored).ToList() : mirrored;
            }

            if (transform is LineArrayCommand lineArray)
            {
                int count = GraphicExpressionEvaluator.EvaluateInteger(lineArray.ArrayNumber, lineArray?.ScriptParameterValues, 1);
                GraphicVector3D step = new(ET(lineArray.VecX, lineArray), ET(lineArray.VecY, lineArray), ET(lineArray.VecZ, lineArray));
                List<IGraphicEntity> result = new();
                for (int i = 0; i < count; i++)
                    result.AddRange(current.Select(x => i == 0 ? x : runtime.Translate(x, new GraphicVector3D(step.X * i, step.Y * i, step.Z * i))));
                return result;
            }

            if (transform is RectangleArrayCommand rectArray)
            {
                int nx = GraphicExpressionEvaluator.EvaluateInteger(rectArray.ArrayNumberX, rectArray?.ScriptParameterValues, 1);
                int ny = GraphicExpressionEvaluator.EvaluateInteger(rectArray.ArrayNumberY, rectArray?.ScriptParameterValues, 1);
                double dx = ET(rectArray.ArraySpaceX, rectArray), dy = ET(rectArray.ArraySpaceY, rectArray);
                List<IGraphicEntity> result = new();
                for (int iy = 0; iy < ny; iy++)
                    for (int ix = 0; ix < nx; ix++)
                        result.AddRange(current.Select(x => ix == 0 && iy == 0 ? x : runtime.Translate(x, new GraphicVector3D(dx * ix, dy * iy, 0))));
                return result;
            }

            if (transform is CircleArrayCommand circleArray)
            {
                int count = GraphicExpressionEvaluator.EvaluateInteger(circleArray.ArrayNumber, circleArray?.ScriptParameterValues, 1);
                double angle = ET(circleArray.Angle, circleArray);
                GraphicPoint3D origin = new(ET(circleArray.OriginX, circleArray), ET(circleArray.OriginY, circleArray), ET(circleArray.OriginZ, circleArray));
                GraphicVector3D axis = circleArray.Axis switch
                {
                    AxisDirectionEnum.X => new GraphicVector3D(1, 0, 0),
                    AxisDirectionEnum.Y => new GraphicVector3D(0, 1, 0),
                    _ => new GraphicVector3D(0, 0, 1)
                };
                List<IGraphicEntity> result = new();
                for (int i = 0; i < count; i++)
                {
                    double a = count <= 1 ? 0 : angle * i / count;
                    result.AddRange(current.Select(x => i == 0 ? x : runtime.Rotate(x, origin, axis, a)));
                }
                return result;
            }

            if (transform is DiscreteArrayCommand discreteArray)
            {
                List<IGraphicEntity> result = new(current);
                foreach (PointString point in discreteArray.Offsets ?? new List<PointString>())
                {
                    if (point == null) continue;
                    GraphicPoint3D offset = EvaluatePoint3(point, discreteArray);
                    if (Math.Abs(offset.X) <= 1e-12 && Math.Abs(offset.Y) <= 1e-12 && Math.Abs(offset.Z) <= 1e-12) continue;
                    result.AddRange(current.Select(x => runtime.Translate(x, new GraphicVector3D(offset.X, offset.Y, offset.Z))));
                }
                return result;
            }

            if (transform is FilletCommand fillet)
            {
                double radius = ET(fillet.Radius, fillet);
                return current.Select(x => runtime.FilletEdges(x, fillet.EdgeReferences, radius, fillet.AllEdges)).ToList();
            }

            if (transform is ChamferCommand chamfer)
            {
                double distance = ET(chamfer.Distance, chamfer);
                return current.Select(x => runtime.ChamferEdges(x, chamfer.EdgeReferences, distance, chamfer.AllEdges)).ToList();
            }

            throw new NotSupportedException(T("Graphics_UnsupportedTransform", transform.GetType().FullName));
        }

        private static BaseCommand Resolve(BaseCommand owner, string id, GraphicBuildContext context)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            BaseCommand direct = owner.InputCommands?.FirstOrDefault(x => x != null && string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            return direct ?? context.ResolveCommandById?.Invoke(id);
        }

        private static GraphicPoint3D MapPoint(SketchPlaneEnum plane, double x, double y) => plane switch
        {
            SketchPlaneEnum.YOZ => new GraphicPoint3D(0, x, y),
            SketchPlaneEnum.XOZ => new GraphicPoint3D(x, 0, y),
            _ => new GraphicPoint3D(x, y, 0)
        };

        private static List<GraphicPoint3D> EvaluatePoints(IEnumerable<Point2String> points, PlanarCommand owner) =>
            (points ?? Enumerable.Empty<Point2String>()).Where(p => p != null)
                .Select(p => MapPoint(owner.Plane, GraphicExpressionEvaluator.Evaluate(p.X, owner), GraphicExpressionEvaluator.Evaluate(p.Y, owner))).ToList();

        private static GraphicPoint3D EvaluatePoint3(PointString point, BaseTransformCommand owner)
        {
            ArgumentNullException.ThrowIfNull(point);
            return new GraphicPoint3D(ET(point.X, owner), ET(point.Y, owner), ET(point.Z, owner));
        }

        private static List<GraphicPoint3D> BuildRegularPolygon(SketchPlaneEnum plane, double cx, double cy, double radius, int count, double rotationDeg = 0d)
        {
            List<GraphicPoint3D> result = new();
            double rotation = rotationDeg * Math.PI / 180d;
            for (int i = 0; i < count; i++)
            {
                double angle = rotation + 2 * Math.PI * i / count;
                result.Add(MapPoint(plane, cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle)));
            }
            return result;
        }

        private static IGraphicEntity[] Single(IGraphicEntity entity) => entity == null ? Array.Empty<IGraphicEntity>() : new[] { entity };
        private static double E(string value, BaseCommand owner) => GraphicExpressionEvaluator.Evaluate(value, owner);
        private static double ET(string value, BaseTransformCommand owner) => GraphicExpressionEvaluator.Evaluate(value, owner?.ScriptParameterValues);
    }
}
