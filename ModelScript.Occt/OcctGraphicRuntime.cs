using ModelScript.Graphics;
using ModelScript.Localization;
using ModelScript.Scripting.Common;
using OcctNet;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Occt
{
    internal sealed class OcctGraphicRuntime : IGraphicRuntime
    {
        private readonly OcctModelingSession _model;
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        public OcctGraphicRuntime(OcctModelingSession model)
        {
            ArgumentNullException.ThrowIfNull(model);
            _model = model;
        }

        public IGraphicEntity CreatePoint(GraphicPoint3D point) => Wrap(_model.MakeVertex(ToPoint(point)));

        public IGraphicEntity CreateLine(GraphicPoint3D start, GraphicPoint3D endPoint)
        {
            OcctModelShape edge = _model.MakeLine(ToPoint(start), ToPoint(endPoint));
            return Wrap(_model.MakeWire(new[] { edge }), true, false);
        }

        public IGraphicEntity CreatePolyline(IReadOnlyList<GraphicPoint3D> points, bool closed)
        {
            ArgumentNullException.ThrowIfNull(points);
            return Wrap(_model.MakePolyline(points.Select(ToPoint), closed), true, closed);
        }

        public IGraphicEntity CreateSpline(IReadOnlyList<GraphicPoint3D> points, bool periodic)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < 2) throw new ArgumentException(T("Occt_SplineMinPoints"), nameof(points));
            OcctModelShape edge = _model.MakeInterpolatedBSpline(points.Select(ToPoint), periodic);
            return Wrap(_model.MakeWire(new[] { edge }), true, periodic);
        }

        public IGraphicEntity CreateEllipse(GraphicPoint3D center, double radiusX, double radiusY, double startAngleDeg, double sweepAngleDeg, bool closed)
        {
            if (radiusX <= 0 || radiusY <= 0)
                throw new ArgumentOutOfRangeException(nameof(radiusX), T("Occt_EllipseRadiusPositive"));

            OcctPoint3d c = ToPoint(center);
            double absSweep = Math.Abs(sweepAngleDeg);
            bool full = absSweep >= 359.999999;
            OcctModelShape edge;

            if (Math.Abs(radiusX - radiusY) <= 1e-9)
            {
                edge = full
                    ? _model.MakeCircle(c, OcctVector3d.UnitZ, radiusX)
                    : _model.MakeArc(c, OcctVector3d.UnitZ, OcctVector3d.UnitX, radiusX, startAngleDeg, startAngleDeg + sweepAngleDeg);
            }
            else if (full)
            {
                double major = Math.Max(radiusX, radiusY);
                double minor = Math.Min(radiusX, radiusY);
                edge = _model.MakeEllipse(c, OcctVector3d.UnitZ, major, minor);
                if (radiusY > radiusX)
                    edge = _model.Rotate(edge, c, OcctVector3d.UnitZ, 90);
            }
            else
            {
                int segmentCount = Math.Max(16, (int)Math.Ceiling(absSweep / 5.0));
                List<OcctPoint3d> samples = new(segmentCount + 1);
                for (int i = 0; i <= segmentCount; i++)
                {
                    double t = startAngleDeg + sweepAngleDeg * i / segmentCount;
                    double r = t * Math.PI / 180.0;
                    samples.Add(new OcctPoint3d(c.X + radiusX * Math.Cos(r), c.Y + radiusY * Math.Sin(r), c.Z));
                }
                edge = _model.MakeInterpolatedBSpline(samples, periodic: false);
            }

            return Wrap(_model.MakeWire(new[] { edge }), true, closed || full);
        }

        public IGraphicEntity CreateBox(double length, double width, double height) => Wrap(_model.MakeBox(length, width, height));

        public IGraphicEntity CreateCone(double bottomRadius, double topRadius, double height) =>
            Wrap(_model.MakeCone(OcctPoint3d.Origin, OcctVector3d.UnitZ, bottomRadius, topRadius, height));

        public IGraphicEntity CreateCylinder(double outerRadius, double innerRadius, double height, double sweepAngleDeg)
        {
            if (outerRadius <= 0) throw new ArgumentOutOfRangeException(nameof(outerRadius), T("Occt_OuterRadiusPositive"));
            if (innerRadius < 0 || innerRadius >= outerRadius) throw new ArgumentOutOfRangeException(nameof(innerRadius), T("Occt_InnerRadiusRange"));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height), T("Occt_HeightPositive"));

            double absSweep = Math.Abs(sweepAngleDeg);
            if (absSweep <= 1e-9) throw new ArgumentOutOfRangeException(nameof(sweepAngleDeg), T("Occt_SweepNonZero"));

            if (absSweep >= 359.999999)
            {
                OcctModelShape outer = _model.MakeCylinder(OcctPoint3d.Origin, OcctVector3d.UnitZ, outerRadius, height);
                if (innerRadius <= 1e-12) return Wrap(outer);
                OcctModelShape inner = _model.MakeCylinder(OcctPoint3d.Origin, OcctVector3d.UnitZ, innerRadius, height);
                return Wrap(RequireAlgorithm(_model.Cut(outer, inner), "Occt_OperationCylinderHollowCut"));
            }

            OcctModelShape outerArc = _model.MakeArc(OcctPoint3d.Origin, OcctVector3d.UnitZ, OcctVector3d.UnitX, outerRadius, 0, sweepAngleDeg);
            double endRadians = sweepAngleDeg * Math.PI / 180.0;
            OcctPoint3d outerStart = new(outerRadius, 0, 0);
            OcctPoint3d outerEnd = new(outerRadius * Math.Cos(endRadians), outerRadius * Math.Sin(endRadians), 0);
            List<OcctModelShape> edges = new() { outerArc };

            if (innerRadius <= 1e-12)
            {
                edges.Add(_model.MakeLine(outerEnd, OcctPoint3d.Origin));
                edges.Add(_model.MakeLine(OcctPoint3d.Origin, outerStart));
            }
            else
            {
                OcctPoint3d innerStart = new(innerRadius, 0, 0);
                OcctPoint3d innerEnd = new(innerRadius * Math.Cos(endRadians), innerRadius * Math.Sin(endRadians), 0);
                edges.Add(_model.MakeLine(outerEnd, innerEnd));
                edges.Add(_model.MakeArc(OcctPoint3d.Origin, OcctVector3d.UnitZ, OcctVector3d.UnitX, innerRadius, sweepAngleDeg, 0));
                edges.Add(_model.MakeLine(innerStart, outerStart));
            }

            OcctModelShape face = _model.MakeFace(_model.MakeWire(edges));
            return Wrap(RequireAlgorithm(_model.Extrude(face, new OcctVector3d(0, 0, height)), "Occt_OperationCylinderSectorExtrude"));
        }

        public IGraphicEntity CreateSphere(double radius) => Wrap(_model.MakeSphere(OcctPoint3d.Origin, radius));

        public IGraphicEntity CreateEllipsoid(double radiusX, double radiusY, double radiusZ)
        {
            if (radiusX <= 0 || radiusY <= 0 || radiusZ <= 0)
                throw new ArgumentOutOfRangeException(nameof(radiusX), T("Occt_EllipsoidRadiusPositive"));

            const int sectionCount = 25;
            List<OcctModelShape> wires = new(sectionCount);
            for (int i = 0; i < sectionCount; i++)
            {
                double t = -0.985 + 1.97 * i / (sectionCount - 1d);
                double z = radiusZ * t;
                double factor = Math.Sqrt(Math.Max(1e-8, 1d - t * t));
                double rx = Math.Max(radiusX * factor, radiusX * 0.01);
                double ry = Math.Max(radiusY * factor, radiusY * 0.01);
                double major = Math.Max(rx, ry);
                double minor = Math.Min(rx, ry);
                OcctPoint3d sectionCenter = new(0, 0, z);
                OcctModelShape edge = _model.MakeEllipse(sectionCenter, OcctVector3d.UnitZ, major, minor);
                if (ry > rx) edge = _model.Rotate(edge, sectionCenter, OcctVector3d.UnitZ, 90);
                wires.Add(_model.MakeWire(new[] { edge }));
            }
            return Wrap(RequireAlgorithm(_model.Loft(wires, true), "Occt_OperationEllipsoidLoft"));
        }

        public IGraphicEntity CreateTorus(double majorRadius, double minorRadius, double sweepAngleDeg)
        {
            if (majorRadius <= 0 || minorRadius <= 0 || minorRadius >= majorRadius)
                throw new ArgumentOutOfRangeException(nameof(minorRadius), T("Occt_TorusRadiiInvalid"));
            double absSweep = Math.Abs(sweepAngleDeg);
            if (absSweep <= 1e-9) throw new ArgumentOutOfRangeException(nameof(sweepAngleDeg), T("Occt_SweepNonZero"));
            if (absSweep >= 359.999999)
                return Wrap(_model.MakeTorus(OcctPoint3d.Origin, OcctVector3d.UnitZ, majorRadius, minorRadius));

            OcctPoint3d profileCenter = new(majorRadius, 0, 0);
            OcctModelShape profileFace = _model.MakeFace(_model.MakeWire(new[] { _model.MakeCircle(profileCenter, OcctVector3d.UnitY, minorRadius) }));
            return Wrap(RequireAlgorithm(_model.Revolve(profileFace, OcctPoint3d.Origin, OcctVector3d.UnitZ, sweepAngleDeg), "Occt_OperationTorusRevolve"));
        }

        public IGraphicEntity CreateWedge(double dx, double dy, double dz, double ltx)
        {
            if (dx <= 0 || dy <= 0 || dz <= 0) throw new ArgumentOutOfRangeException(nameof(dx), "Wedge dimensions must be positive");
            return Wrap(_model.MakeWedge(dx, dy, dz, ltx));
        }

        public IGraphicEntity CreateHelix(double radius, double pitch, double turns)
        {
            if (radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius), "Helix radius must be positive");
            if (pitch <= 0) throw new ArgumentOutOfRangeException(nameof(pitch), "Helix pitch must be positive");
            if (turns <= 0) throw new ArgumentOutOfRangeException(nameof(turns), "Helix turns must be positive");
            return Wrap(_model.MakeHelix(radius, pitch, turns, OcctPoint3d.Origin, OcctVector3d.UnitZ, OcctVector3d.UnitX), isWire: true, isClosed: false);
        }

        public IGraphicEntity OffsetSolid(IGraphicEntity solid, double offset, double tolerance)
        {
            OcctGraphicEntity source = Required(solid);
            return Wrap(RequireAlgorithm(_model.OffsetShape(source.Shape, offset, tolerance <= 0 ? 1e-4 : tolerance), "Occt_OperationOffset"));
        }

        public IGraphicEntity Extrude(IGraphicEntity profile, GraphicVector3D direction, bool isSmartSolid)
        {
            OcctGraphicEntity source = Required(profile);
            OcctModelShape profileShape = isSmartSolid ? TryMakeFace(source) : source.Shape;
            return Wrap(RequireAlgorithm(_model.Extrude(profileShape, ToVector(direction)), "Occt_OperationExtrude"));
        }

        public IGraphicEntity Revolve(IGraphicEntity profile, GraphicVector3D axis, double sweepAngleDeg, bool isSmartSolid)
        {
            OcctGraphicEntity source = Required(profile);
            OcctModelShape profileShape = isSmartSolid ? TryMakeFace(source) : source.Shape;
            return Wrap(RequireAlgorithm(_model.Revolve(profileShape, OcctPoint3d.Origin, ToVector(axis), sweepAngleDeg), "Occt_OperationRevolve"));
        }

        public IGraphicEntity Sweep(IGraphicEntity profile, IGraphicEntity path, bool isSmartSolid)
        {
            OcctGraphicEntity profileEntity = Required(profile);
            OcctGraphicEntity pathEntity = Required(path);
            OcctModelShape profileShape = isSmartSolid ? TryMakeFace(profileEntity) : profileEntity.Shape;
            return Wrap(RequireAlgorithm(_model.Sweep(EnsureWire(pathEntity), profileShape), "Occt_OperationSweep"));
        }

        public IGraphicEntity Loft(IReadOnlyList<IGraphicEntity> sections, bool isSolid)
        {
            ArgumentNullException.ThrowIfNull(sections);
            return Wrap(RequireAlgorithm(_model.Loft(sections.Select(x => EnsureWire(Required(x))).ToArray(), isSolid), "Occt_OperationLoft"));
        }

        public IGraphicEntity ApplyBoolean(IGraphicEntity primarySolid, IGraphicEntity secondarySolid, string operationName)
        {
            OcctModelShape left = Required(primarySolid).Shape;
            OcctModelShape right = Required(secondarySolid).Shape;
            OcctBooleanOperation operation = operationName switch
            {
                "Subtract" => OcctBooleanOperation.Cut,
                "Union" => OcctBooleanOperation.Fuse,
                "Intersect" => OcctBooleanOperation.Common,
                _ => throw new NotSupportedException(T("Occt_BooleanUnsupported", operationName))
            };
            return Wrap(RequireAlgorithm(_model.Boolean(operation, left, right), "Occt_OperationBoolean"));
        }

        public IGraphicEntity FilletEdges(IGraphicEntity entity, IReadOnlyList<EdgeTopologyReference> edgeReferences, double radius, bool allEdges)
        {
            OcctGraphicEntity source = Required(entity);
            int[] indices = ResolveEdgeIndices(source.Shape, edgeReferences, allEdges);
            if (indices.Length == 0) return source;
            return Wrap(RequireAlgorithm(_model.FilletEdges(source.Shape, indices, radius), "Occt_OperationFillet"));
        }

        public IGraphicEntity ChamferEdges(IGraphicEntity entity, IReadOnlyList<EdgeTopologyReference> edgeReferences, double distance, bool allEdges)
        {
            OcctGraphicEntity source = Required(entity);
            int[] indices = ResolveEdgeIndices(source.Shape, edgeReferences, allEdges);
            if (indices.Length == 0) return source;
            return Wrap(RequireAlgorithm(_model.ChamferEdges(source.Shape, indices, distance), "Occt_OperationChamfer"));
        }

        public IGraphicEntity CreateCurveSet(IReadOnlyList<IGraphicEntity> curves)
        {
            if (curves == null || curves.Count == 0)
                throw new ArgumentException(T("Occt_CurveSetEmpty"), nameof(curves));

            List<OcctModelShape> edges = new();
            foreach (IGraphicEntity curve in curves)
            {
                OcctGraphicEntity entity = Required(curve);
                IReadOnlyList<OcctModelShape> childEdges = _model.GetEdges(entity.Shape);
                if (childEdges != null && childEdges.Count > 0) edges.AddRange(childEdges);
                else edges.Add(entity.Shape);
            }

            try { return Wrap(_model.MakeWire(edges), true, false); }
            catch { return Wrap(_model.MakeCompound(edges)); }
        }

        public IGraphicEntity Translate(IGraphicEntity entity, GraphicVector3D offset) => Transform(entity, shape => _model.Translate(shape, ToVector(offset)));
        public IGraphicEntity Rotate(IGraphicEntity entity, GraphicPoint3D axisPoint, GraphicVector3D axisDirection, double angleDeg) => Transform(entity, shape => _model.Rotate(shape, ToPoint(axisPoint), ToVector(axisDirection), angleDeg));
        public IGraphicEntity Scale(IGraphicEntity entity, GraphicPoint3D center, double factorX, double factorY, double factorZ) => Transform(entity, shape => _model.Scale(shape, ToPoint(center), factorX, factorY, factorZ));
        public IGraphicEntity MirrorPlane(IGraphicEntity entity, GraphicPoint3D planePoint, GraphicVector3D planeNormal) => Transform(entity, shape => _model.MirrorPlane(shape, ToPoint(planePoint), ToVector(planeNormal)));

        private int[] ResolveEdgeIndices(OcctModelShape shape, IReadOnlyList<EdgeTopologyReference> edgeReferences, bool allEdges)
        {
            if (allEdges)
                return Enumerable.Range(0, _model.GetEdges(shape)?.Count ?? 0).ToArray();

            List<int> indices = new();
            foreach (EdgeTopologyReference edgeReference in edgeReferences ?? Array.Empty<EdgeTopologyReference>())
            {
                if (edgeReference == null) continue;
                OcctTopologyReferenceResult resolved = _model.ResolveTopologyReference(shape, OcctEdgeTopologyReferenceMapper.ToOcct(edgeReference));
                if (resolved.Status != OcctTopologyReferenceStatus.Resolved || resolved.Shape is not OcctModelShape resolvedEdge)
                    throw new InvalidOperationException(T("Occt_EdgeReferenceUnresolved", resolved.Status));

                OcctTopologyReference refreshed = _model.CreateTopologyReference(shape, resolvedEdge);
                if (refreshed.ShapeType != OcctShapeType.Edge || refreshed.RuntimeIndexHint < 0)
                    throw new InvalidOperationException(T("Occt_EdgeReferenceUnresolved", OcctTopologyReferenceStatus.NotFound));
                indices.Add(refreshed.RuntimeIndexHint);
            }
            return indices.Distinct().OrderBy(x => x).ToArray();
        }

        private static OcctGraphicEntity Transform(IGraphicEntity entity, Func<OcctModelShape, OcctModelShape> transform)
        {
            OcctGraphicEntity source = Required(entity);
            return Wrap(transform(source.Shape), source.IsWire, source.IsClosed);
        }

        private OcctModelShape TryMakeFace(OcctGraphicEntity entity)
        {
            if (!entity.IsWire) return entity.Shape;
            try { return _model.MakeFace(entity.Shape); }
            catch when (!entity.IsClosed) { return entity.Shape; }
        }

        private OcctModelShape EnsureWire(OcctGraphicEntity entity)
        {
            if (entity.IsWire) return entity.Shape;
            IReadOnlyList<OcctModelShape> edges = _model.GetEdges(entity.Shape);
            if (edges == null || edges.Count == 0) throw new InvalidOperationException(T("Occt_WireConversionFailed"));
            return _model.MakeWire(edges);
        }

        private static OcctGraphicEntity Required(IGraphicEntity value)
        {
            if (value is OcctGraphicEntity entity) return entity;
            throw new ArgumentException(T("Occt_RuntimeEntityInvalid"), nameof(value));
        }

        private static OcctGraphicEntity Wrap(OcctModelShape shape, bool isWire = false, bool isClosed = false) => new(shape, isWire, isClosed);
        private static OcctPoint3d ToPoint(GraphicPoint3D value) => new(value.X, value.Y, value.Z);
        private static OcctVector3d ToVector(GraphicVector3D value) => new(value.X, value.Y, value.Z);

        private static OcctModelShape RequireAlgorithm(OcctModelAlgorithmResult result, string operationResourceKey)
        {
            if (result == null || !result.Succeeded || result.HasErrors || !result.Shape.IsValid)
            {
                string report = string.IsNullOrWhiteSpace(result?.Report) ? T("Occt_UnknownError") : result.Report;
                throw new InvalidOperationException(T("Occt_AlgorithmFailed", T(operationResourceKey), report));
            }
            return result.Shape;
        }
    }
}
