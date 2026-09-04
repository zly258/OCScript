using OcctNet;
using System;
using System.Collections.Generic;

namespace ModelScript.Occt
{
    /// <summary>
    /// Owns one independently rebuildable output branch. A branch contains one output command and
    /// every command it depends on, all built in the same modeling session.
    /// </summary>
    internal sealed class OcctCommandBranch : IDisposable
    {
        public string RootCommandId { get; init; }
        public OcctModelingSession Model { get; init; }
        public IReadOnlyList<OcctPreviewItem> Items { get; init; } = Array.Empty<OcctPreviewItem>();
        public HashSet<string> Dependencies { get; init; } = new(StringComparer.OrdinalIgnoreCase);

        public void Dispose() => Model?.Dispose();
    }
}
