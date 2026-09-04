using ModelScript.Graphics;
using OcctNet;

namespace ModelScript.Occt
{
    internal sealed class OcctGraphicEntity : IGraphicEntity
    {
        public OcctGraphicEntity(OcctModelShape shape, bool isWire = false, bool isClosed = false)
        {
            Shape = shape;
            IsWire = isWire;
            IsClosed = isClosed;
        }

        public OcctModelShape Shape { get; }
        public bool IsWire { get; }
        public bool IsClosed { get; }
    }
}
