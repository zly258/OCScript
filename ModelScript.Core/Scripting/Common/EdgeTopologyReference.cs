namespace ModelScript.Scripting.Common
{
    /// <summary>
    /// Kernel-neutral persistent fingerprint of an edge inside a command result.
    /// RuntimeIndexHint is only a lookup hint; geometry/topology fields carry the stable identity.
    /// </summary>
    public sealed class EdgeTopologyReference
    {
        public int Version { get; set; }
        public int RuntimeIndexHint { get; set; }
        public int CurveType { get; set; }
        public double Measure { get; set; }
        public double CenterX { get; set; }
        public double CenterY { get; set; }
        public double CenterZ { get; set; }
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MinZ { get; set; }
        public double MaxX { get; set; }
        public double MaxY { get; set; }
        public double MaxZ { get; set; }
        public double Tolerance { get; set; }
        public int Orientation { get; set; }
        public int VertexCount { get; set; }
        public int EdgeCount { get; set; }
        public int FaceCount { get; set; }
    }
}
