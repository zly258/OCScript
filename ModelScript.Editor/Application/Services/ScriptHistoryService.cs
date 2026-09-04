using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.Collections.Generic;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Manages document undo/redo history and dirty state tracking.
    /// Fully decoupled from UI controls and dispatchers.
    /// </summary>
    public sealed class ScriptHistoryService
    {
        private readonly Stack<string> _undoHistory = new();
        private readonly Stack<string> _redoHistory = new();
        private string _historyBaselineJson;
        private string _savedHistoryJson;
        private string _historyScriptId;

        public bool CanUndo => _undoHistory.Count > 0;
        public bool CanRedo => _redoHistory.Count > 0;
        public int UndoCount => _undoHistory.Count;
        public int RedoCount => _redoHistory.Count;
        public string HistoryScriptId => _historyScriptId;

        public void Reset(ScriptInfo script)
        {
            _undoHistory.Clear();
            _redoHistory.Clear();
            _historyScriptId = script?.Id;
            _historyBaselineJson = SerializeSafe(script);
            _savedHistoryJson = _historyBaselineJson;
        }

        public bool Capture(ScriptInfo script, bool isCurrentDirty)
        {
            if (script == null)
                return false;

            string current = SerializeSafe(script);
            if (current == null)
                return false;

            if (!string.Equals(_historyScriptId, script.Id, StringComparison.OrdinalIgnoreCase))
            {
                Reset(script);
                return false;
            }

            if (_historyBaselineJson == null)
            {
                _historyBaselineJson = current;
            }
            else if (!string.Equals(current, _historyBaselineJson, StringComparison.Ordinal))
            {
                _undoHistory.Push(_historyBaselineJson);
                _historyBaselineJson = current;
                _redoHistory.Clear();
            }

            if (!isCurrentDirty)
                _savedHistoryJson = current;

            return true;
        }

        public bool TryUndo(ScriptInfo currentScript, out ScriptInfo restoredScript, out string restoredJson, out bool isDirty)
        {
            restoredScript = null;
            restoredJson = null;
            isDirty = false;

            if (_undoHistory.Count == 0 || currentScript == null)
                return false;

            string currentJson = SerializeSafe(currentScript);
            if (currentJson == null)
                return false;

            string targetJson = _undoHistory.Pop();
            _redoHistory.Push(currentJson);

            try
            {
                restoredScript = ScriptJsonSerializer.Deserialize(targetJson);
            }
            catch
            {
                return false;
            }

            _historyScriptId = restoredScript.Id;
            _historyBaselineJson = targetJson;
            restoredJson = targetJson;
            isDirty = !string.Equals(targetJson, _savedHistoryJson, StringComparison.Ordinal);
            return true;
        }

        public bool TryRedo(ScriptInfo currentScript, out ScriptInfo restoredScript, out string restoredJson, out bool isDirty)
        {
            restoredScript = null;
            restoredJson = null;
            isDirty = false;

            if (_redoHistory.Count == 0 || currentScript == null)
                return false;

            string currentJson = SerializeSafe(currentScript);
            if (currentJson == null)
                return false;

            string targetJson = _redoHistory.Pop();
            _undoHistory.Push(currentJson);

            try
            {
                restoredScript = ScriptJsonSerializer.Deserialize(targetJson);
            }
            catch
            {
                return false;
            }

            _historyScriptId = restoredScript.Id;
            _historyBaselineJson = targetJson;
            restoredJson = targetJson;
            isDirty = !string.Equals(targetJson, _savedHistoryJson, StringComparison.Ordinal);
            return true;
        }

        public void MarkSaved(ScriptInfo script)
        {
            string current = SerializeSafe(script);
            if (current != null)
                _savedHistoryJson = current;
        }

        public bool IsDirty(ScriptInfo script)
        {
            string current = SerializeSafe(script);
            return !string.Equals(current, _savedHistoryJson, StringComparison.Ordinal);
        }

        private static string SerializeSafe(ScriptInfo script)
        {
            if (script == null)
                return null;
            try { return ScriptJsonSerializer.Serialize(script); }
            catch { return null; }
        }
    }
}
