using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.Collections.Generic;
using System.IO;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Operations for discovering, loading, validating, and installing sample models into the user library.
    /// </summary>
    public static class ScriptSampleService
    {
        public static string ResolveSampleFilePath(string baseDirectory, string fileName, string culture = null)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory) || string.IsNullOrWhiteSpace(fileName))
                return null;

            culture ??= LanguageManager.Instance.CurrentLanguage == "en-US" ? "en-US" : "zh-CN";

            string path = Path.Combine(baseDirectory, "Samples", culture, fileName);
            if (File.Exists(path))
                return path;

            string zhPath = Path.Combine(baseDirectory, "Samples", "zh-CN", fileName);
            if (File.Exists(zhPath))
                return zhPath;

            string enPath = Path.Combine(baseDirectory, "Samples", "en-US", fileName);
            if (File.Exists(enPath))
                return enPath;

            string directPath = Path.Combine(baseDirectory, "Samples", fileName);
            return File.Exists(directPath) ? directPath : null;
        }

        public static ScriptInfo PrepareSampleForInstall(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException($"Sample file not found: {filePath}", filePath);

            string json = File.ReadAllText(filePath);
            ScriptInfo sample = ScriptJsonSerializer.Deserialize(json);
            if (sample == null)
                throw new InvalidDataException($"Failed to deserialize sample from {filePath}");

            sample.Id = Guid.NewGuid().ToString("N");
            sample.Location = ScriptStoragePaths.GetScriptLibraryPath();
            ScriptModelContextService.Normalize(sample);

            ScriptValidationResult validation = ScriptValidator.ValidateForSave(sample);
            if (!validation.Success)
                throw new InvalidDataException(validation.GetMessage());

            return sample;
        }

        public static ScriptInfo InstallSample(string baseDirectory, string fileName, string culture = null)
        {
            string path = ResolveSampleFilePath(baseDirectory, fileName, culture);
            if (path == null)
                throw new FileNotFoundException($"Sample file '{fileName}' was not found.");

            ScriptInfo sample = PrepareSampleForInstall(path);
            ScriptHelper.SaveToJson(sample);
            return sample;
        }

        public static IReadOnlyList<ScriptInfo> InstallAllSamples(string baseDirectory, string culture)
        {
            List<ScriptInfo> installed = new();
            if (string.IsNullOrWhiteSpace(baseDirectory))
                return installed;

            culture ??= "zh-CN";
            string targetDir = Path.Combine(baseDirectory, "Samples", culture);
            if (!Directory.Exists(targetDir))
                targetDir = Path.Combine(baseDirectory, "Samples");

            if (!Directory.Exists(targetDir))
                return installed;

            string[] files = Directory.GetFiles(targetDir, "*.json", SearchOption.TopDirectoryOnly);
            foreach (string file in files)
            {
                try
                {
                    ScriptInfo sample = PrepareSampleForInstall(file);
                    ScriptHelper.SaveToJson(sample);
                    installed.Add(sample);
                }
                catch
                {
                    // Ignore corrupted individual sample files during batch import.
                }
            }

            return installed;
        }
    }
}
