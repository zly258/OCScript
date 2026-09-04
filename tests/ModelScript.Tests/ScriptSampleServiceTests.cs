using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Application.Services;
using ModelScript.Scripting.Models;
using System;
using System.IO;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ScriptSampleServiceTests
    {
        [TestMethod]
        public void ResolvesExistingSamplePath()
        {
            ScriptSampleService service = new();
            string repoRoot = FindRepositoryRoot();

            string zhPath = service.ResolveSampleFilePath(repoRoot, "beam.json", "zh-CN");
            Assert.IsNotNull(zhPath);
            Assert.IsTrue(File.Exists(zhPath));

            string enPath = service.ResolveSampleFilePath(repoRoot, "beam.json", "en-US");
            Assert.IsNotNull(enPath);
            Assert.IsTrue(File.Exists(enPath));
        }

        [TestMethod]
        public void PrepareSampleForInstallGeneratesNewIdAndNormalizes()
        {
            ScriptSampleService service = new();
            string repoRoot = FindRepositoryRoot();
            string path = Path.Combine(repoRoot, "Samples", "zh-CN", "beam.json");

            ScriptValidator validator = new();
            ScriptInfo prepared = service.PrepareSampleForInstall(path, validator);

            Assert.IsNotNull(prepared);
            Assert.IsNotNull(prepared.Id);
            Assert.AreEqual(32, prepared.Id.Length);
            Assert.IsNotNull(prepared.Location);
            Assert.IsTrue(prepared.InputCommands.Count > 0);
        }

        private static string FindRepositoryRoot()
        {
            string current = Directory.GetCurrentDirectory();
            while (!string.IsNullOrEmpty(current))
            {
                if (Directory.Exists(Path.Combine(current, "Samples")) &&
                    File.Exists(Path.Combine(current, "ModelScript.sln")))
                {
                    return current;
                }
                current = Path.GetDirectoryName(current);
            }
            return AppContext.BaseDirectory;
        }
    }
}
