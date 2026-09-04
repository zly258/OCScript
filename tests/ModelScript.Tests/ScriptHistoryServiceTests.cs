using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Application.Services;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Models;
using System.Collections.Generic;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ScriptHistoryServiceTests
    {
        [TestMethod]
        public void InitialStateHasNoUndoOrRedo()
        {
            ScriptHistoryService history = new();
            Assert.IsFalse(history.CanUndo);
            Assert.IsFalse(history.CanRedo);
            Assert.AreEqual(0, history.UndoCount);
            Assert.AreEqual(0, history.RedoCount);
        }

        [TestMethod]
        public void CapturePushesUndoWhenModified()
        {
            ScriptHistoryService history = new();
            ScriptInfo script = CreateSampleScript("Script1");

            history.Reset(script);
            Assert.IsFalse(history.CanUndo);

            // Mutate script
            script.Name = "Script1-Modified";
            bool captured = history.Capture(script, isCurrentDirty: true);

            Assert.IsTrue(captured);
            Assert.IsTrue(history.CanUndo);
            Assert.AreEqual(1, history.UndoCount);
            Assert.IsFalse(history.CanRedo);
        }

        [TestMethod]
        public void UndoAndRedoRestoreStatesCorrectly()
        {
            ScriptHistoryService history = new();
            ScriptInfo script = CreateSampleScript("Original");
            history.Reset(script);

            script.Name = "Edit1";
            history.Capture(script, isCurrentDirty: true);

            script.Name = "Edit2";
            history.Capture(script, isCurrentDirty: true);

            Assert.AreEqual(2, history.UndoCount);

            // Undo once -> Edit1
            bool undone1 = history.TryUndo(script, out ScriptInfo restored1, out _, out bool dirty1);
            Assert.IsTrue(undone1);
            Assert.AreEqual("Edit1", restored1.Name);
            Assert.IsTrue(dirty1);
            Assert.IsTrue(history.CanRedo);

            // Undo second time -> Original
            bool undone2 = history.TryUndo(restored1, out ScriptInfo restored2, out _, out bool dirty2);
            Assert.IsTrue(undone2);
            Assert.AreEqual("Original", restored2.Name);
            Assert.IsFalse(dirty2); // Matches saved original!

            // Redo once -> Edit1
            bool redone1 = history.TryRedo(restored2, out ScriptInfo restoredRedo1, out _, out bool dirtyRedo1);
            Assert.IsTrue(redone1);
            Assert.AreEqual("Edit1", restoredRedo1.Name);
            Assert.IsTrue(dirtyRedo1);
        }

        [TestMethod]
        public void ResetClearsHistoryForNewScript()
        {
            ScriptHistoryService history = new();
            ScriptInfo script1 = CreateSampleScript("Script1");
            history.Reset(script1);
            script1.Name = "Script1-Edited";
            history.Capture(script1, isCurrentDirty: true);

            Assert.IsTrue(history.CanUndo);

            ScriptInfo script2 = CreateSampleScript("Script2");
            history.Reset(script2);

            Assert.IsFalse(history.CanUndo);
            Assert.IsFalse(history.CanRedo);
            Assert.AreEqual(script2.Id, history.HistoryScriptId);
        }

        private static ScriptInfo CreateSampleScript(string name)
        {
            return new ScriptInfo
            {
                Id = System.Guid.NewGuid().ToString("N"),
                Name = name,
                Group = "TestGroup",
                InputCommands = new List<ModelScript.Scripting.Commands.BaseCommand>
                {
                    new PointCommand
                    {
                        Id = System.Guid.NewGuid().ToString("N"),
                        Name = "Pt1"
                    }
                }
            };
        }
    }
}
