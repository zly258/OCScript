using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Common;
using System;
using System.Collections.Generic;

namespace ModelScript.Graphics
{
    public struct GraphicPoint3D
    {
        public GraphicPoint3D(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
    }

    public struct GraphicVector3D
    {
        public GraphicVector3D(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
    }

    /// <summary>Kernel-neutral entity produced by a graphics runtime.</summary>
    public interface IGraphicEntity
    {
    }

    /// <summary>Minimal abstraction of the modeling kernel. The Editor does not depend on OCCT.</summary>
    public interface IGraphicRuntime
    {
        IGraphicEntity CreatePoint(GraphicPoint3D point);
        IGraphicEntity CreateLine(GraphicPoint3D start, GraphicPoint3D endPoint);
        IGraphicEntity CreatePolyline(IReadOnlyList<GraphicPoint3D> points, bool closed);
        IGraphicEntity CreateSpline(IReadOnlyList<GraphicPoint3D> points, bool periodic);
        IGraphicEntity CreateEllipse(GraphicPoint3D center, double radiusX, double radiusY, double startAngleDeg, double sweepAngleDeg, bool closed);

        IGraphicEntity CreateBox(double length, double width, double height);
        IGraphicEntity CreateCone(double bottomRadius, double topRadius, double height);
        IGraphicEntity CreateCylinder(double outerRadius, double innerRadius, double height, double sweepAngleDeg);
        IGraphicEntity CreateSphere(double radius);
        IGraphicEntity CreateEllipsoid(double radiusX, double radiusY, double radiusZ);
        IGraphicEntity CreateTorus(double majorRadius, double minorRadius, double sweepAngleDeg);
        IGraphicEntity CreateWedge(double dx, double dy, double dz, double ltx);
        IGraphicEntity CreateHelix(double radius, double pitch, double turns);
        IGraphicEntity OffsetSolid(IGraphicEntity solid, double offset, double tolerance);

        IGraphicEntity Extrude(IGraphicEntity profile, GraphicVector3D direction, bool isSmartSolid);
        IGraphicEntity Revolve(IGraphicEntity profile, GraphicVector3D axis, double sweepAngleDeg, bool isSmartSolid);
        IGraphicEntity Sweep(IGraphicEntity profile, IGraphicEntity path, bool isSmartSolid);
        IGraphicEntity Loft(IReadOnlyList<IGraphicEntity> sections, bool isSolid);
        IGraphicEntity ApplyBoolean(IGraphicEntity primarySolid, IGraphicEntity secondarySolid, string operationName);
        IGraphicEntity FilletEdges(IGraphicEntity entity, IReadOnlyList<EdgeTopologyReference> edgeReferences, double radius, bool allEdges);
        IGraphicEntity ChamferEdges(IGraphicEntity entity, IReadOnlyList<EdgeTopologyReference> edgeReferences, double distance, bool allEdges);

        IGraphicEntity CreateCurveSet(IReadOnlyList<IGraphicEntity> curves);
        IGraphicEntity Translate(IGraphicEntity entity, GraphicVector3D offset);
        IGraphicEntity Rotate(IGraphicEntity entity, GraphicPoint3D axisPoint, GraphicVector3D axisDirection, double angleDeg);
        IGraphicEntity Scale(IGraphicEntity entity, GraphicPoint3D center, double factorX, double factorY, double factorZ);
        IGraphicEntity MirrorPlane(IGraphicEntity entity, GraphicPoint3D planePoint, GraphicVector3D planeNormal);
    }

    public sealed class GraphicBuildContext
    {
        public Func<string, BaseCommand> ResolveCommandById { get; set; }
        public IDictionary<BaseCommand, IReadOnlyList<IGraphicEntity>> Cache { get; } = new Dictionary<BaseCommand, IReadOnlyList<IGraphicEntity>>();
    }
}
