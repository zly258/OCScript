using ModelScript.Scripting.Common;
using OcctNet;

namespace ModelScript.Occt
{
    internal static class OcctEdgeTopologyReferenceMapper
    {
        public static EdgeTopologyReference FromOcct(OcctTopologyReference value) => new()
        {
            Version = value.Version,
            RuntimeIndexHint = value.RuntimeIndexHint,
            CurveType = (int)value.CurveType,
            Measure = value.Measure,
            CenterX = value.Center.X,
            CenterY = value.Center.Y,
            CenterZ = value.Center.Z,
            MinX = value.Bounds.MinX,
            MinY = value.Bounds.MinY,
            MinZ = value.Bounds.MinZ,
            MaxX = value.Bounds.MaxX,
            MaxY = value.Bounds.MaxY,
            MaxZ = value.Bounds.MaxZ,
            Tolerance = value.Tolerance,
            Orientation = (int)value.Orientation,
            VertexCount = value.VertexCount,
            EdgeCount = value.EdgeCount,
            FaceCount = value.FaceCount
        };

        public static OcctTopologyReference ToOcct(EdgeTopologyReference value) => new(
            value.Version,
            OcctShapeType.Edge,
            value.RuntimeIndexHint,
            (OcctCurveType)value.CurveType,
            OcctSurfaceType.Other,
            value.Measure,
            new OcctPoint3d(value.CenterX, value.CenterY, value.CenterZ),
            new OcctBounds
            {
                MinX = value.MinX,
                MinY = value.MinY,
                MinZ = value.MinZ,
                MaxX = value.MaxX,
                MaxY = value.MaxY,
                MaxZ = value.MaxZ
            },
            value.Tolerance,
            (OcctModelOrientation)value.Orientation,
            value.VertexCount,
            value.EdgeCount,
            value.FaceCount);
    }
}
