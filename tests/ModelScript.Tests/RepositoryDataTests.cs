using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Application.Services;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ModelScript.Tests;

[TestClass]
public sealed class RepositoryDataTests
{
    private static readonly XName XamlKey =
        XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml");

    [TestMethod]
    public void SamplesDeserializeAndUseUniqueIds()
    {
        string samplesDirectory = Path.Combine(FindRepositoryRoot(), "Samples");
        string[] files = Directory.GetFiles(samplesDirectory, "*.json", SearchOption.AllDirectories);
        Assert.IsTrue(files.Length > 0, "No sample documents were found.");

        foreach (string file in files.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            ScriptInfo script = ScriptJsonSerializer.Deserialize(File.ReadAllText(file));
            Assert.IsTrue(Guid.TryParseExact(script.Id, "N", out _),
                $"{Path.GetFileName(file)} has an invalid root id.");

            string[] commandIds = script.InputCommands.Select(command => command.Id).ToArray();
            foreach (string id in commandIds)
                Assert.IsTrue(Guid.TryParseExact(id, "N", out _),
                    $"{Path.GetFileName(file)} has an invalid command id: {id}");

            Assert.AreEqual(
                commandIds.Length,
                commandIds.Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                $"{Path.GetFileName(file)} contains duplicate command ids.");

            ScriptModelContextService.Normalize(script);
            ScriptValidator validator = new();
            var runValidation = validator.ValidateForRun(script);
            Assert.IsTrue(runValidation.Success, $"{Path.GetFileName(file)} failed run validation: {runValidation.GetMessage()}");
        }
    }

    [TestMethod]
    public void LocalizationDictionaryPairsHaveIdenticalKeys()
    {
        string directory = Path.Combine(
            FindRepositoryRoot(),
            "ModelScript.Editor",
            "Presentation",
            "Localization",
            "Dictionaries");

        string[] englishFiles = Directory.GetFiles(directory, "*.en-US.xaml", SearchOption.TopDirectoryOnly);
        string[] chineseFiles = Directory.GetFiles(directory, "*.zh-CN.xaml", SearchOption.TopDirectoryOnly);
        Assert.IsTrue(englishFiles.Length > 0, "No en-US dictionaries were found.");
        Assert.AreEqual(englishFiles.Length, chineseFiles.Length, "Localization dictionary pair count differs.");

        foreach (string englishFile in englishFiles.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            string baseName = Path.GetFileName(englishFile)[..^".en-US.xaml".Length];
            string chineseFile = Path.Combine(directory, baseName + ".zh-CN.xaml");
            Assert.IsTrue(File.Exists(chineseFile), $"Missing zh-CN dictionary for {baseName}.");

            string[] englishKeys = ReadKeys(englishFile);
            string[] chineseKeys = ReadKeys(chineseFile);
            CollectionAssert.AreEqual(englishKeys, chineseKeys, $"Localization keys differ for {baseName}.");
        }
    }

    private static string[] ReadKeys(string path)
    {
        string[] keys = XDocument.Load(path)
            .Descendants()
            .Attributes(XamlKey)
            .Select(attribute => attribute.Value)
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToArray();

        Assert.IsTrue(keys.Length > 0, $"{Path.GetFileName(path)} contains no keyed resources.");
        Assert.AreEqual(
            keys.Length,
            keys.Distinct(StringComparer.Ordinal).Count(),
            $"{Path.GetFileName(path)} contains duplicate resource keys.");
        return keys;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ModelScript.sln")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("ModelScript repository root was not found.");
    }
}
