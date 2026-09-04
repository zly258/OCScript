using OcctNet;

namespace ModelScript.Occt
{
    internal sealed class OcctPreviewItem
    {
        public string BranchId { get; init; }
        public string CommandId { get; init; }
        public string SceneKey { get; init; }
        public string Name { get; init; }
        public string Color { get; init; }
        public int Index { get; init; }
        public OcctModelingSession SourceModel { get; init; }
        public OcctModelShape Shape { get; init; }
    }
}
