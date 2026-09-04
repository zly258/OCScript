using Microsoft.Win32;
using ModelScript.Application.Runtime;
using ModelScript.Application.Services;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.IO;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private void ExportCurrentModel()
        {
            if (_runtime is not IModelExportController exporter || !exporter.HasModel)
            {
                LogInfo(T("Log_GenerateBeforeExport"));
                return;
            }

            SaveFileDialog dialog = new()
            {
                Title = T("Dialog_ExportModel"),
                Filter = "STEP (*.stp;*.step)|*.stp;*.step|IGES (*.igs;*.iges)|*.igs;*.iges",
                DefaultExt = ".stp",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = GetSelectedScript()?.Name ?? "Model"
            };
            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                exporter.ExportModel(dialog.FileName);
                string extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                string format = extension is ".igs" or ".iges" ? "IGES" : "STEP";
                AppendLog("INFO", T("Log_CadExported", format, dialog.FileName));
                if (format == "IGES")
                    AppendLog("INFO", T("Log_IgesGeometryOnly"));
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_ExportFailed", ex.Message));
            }
        }

        private void InstallSample(string fileName, string culture = null)
        {
            try
            {
                culture ??= LanguageManager.Instance.CurrentLanguage == "en-US" ? "en-US" : "zh-CN";
                string path = Path.Combine(AppContext.BaseDirectory, "Samples", culture, fileName);
                if (!File.Exists(path))
                {
                    string directPath = Path.Combine(AppContext.BaseDirectory, "Samples", fileName);
                    if (File.Exists(directPath))
                        path = directPath;
                    else
                    {
                        string fallback = Path.Combine(AppContext.BaseDirectory, "Samples", "zh-CN", fileName);
                        if (File.Exists(fallback))
                            path = fallback;
                        else
                        {
                            LogWarning(T("Log_SampleMissing", path));
                            return;
                        }
                    }
                }

                ScriptInfo sample = ScriptJsonSerializer.Deserialize(File.ReadAllText(path));
                sample.Id = Guid.NewGuid().ToString("N");
                sample.Location = ScriptStoragePaths.GetScriptLibraryPath();
                ScriptModelContextService.Normalize(sample);
                var validation = _session.ValidateForSave(sample);
                if (!validation.Success)
                    throw new InvalidDataException(validation.GetMessage());
                ScriptHelper.SaveToJson(sample);
                _scriptTreeEditService.AddOrSelectScript(TvScripts, sample);
                AppendLog("INFO", T("Log_SampleAdded", sample.Name));
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_SampleLoadFailed", ex.Message));
            }
        }

        private void InstallAllSamples(string culture)
        {
            try
            {
                string targetDir = Path.Combine(AppContext.BaseDirectory, "Samples", culture);
                if (!Directory.Exists(targetDir))
                    targetDir = Path.Combine(AppContext.BaseDirectory, "Samples");

                if (!Directory.Exists(targetDir))
                {
                    LogWarning(T("Log_SampleMissing", targetDir));
                    return;
                }

                string[] files = Directory.GetFiles(targetDir, "*.json", SearchOption.TopDirectoryOnly);
                int count = 0;
                foreach (string file in files)
                {
                    try
                    {
                        ScriptInfo sample = ScriptJsonSerializer.Deserialize(File.ReadAllText(file));
                        sample.Id = Guid.NewGuid().ToString("N");
                        sample.Location = ScriptStoragePaths.GetScriptLibraryPath();
                        ScriptModelContextService.Normalize(sample);
                        var validation = _session.ValidateForSave(sample);
                        if (!validation.Success) continue;
                        ScriptHelper.SaveToJson(sample);
                        _scriptTreeEditService.AddOrSelectScript(TvScripts, sample);
                        count++;
                    }
                    catch
                    {
                        // Continue importing remaining files
                    }
                }

                string msg = culture == "en-US"
                    ? $"Successfully loaded {count} English samples."
                    : $"成功载入 {count} 个中文案例。";
                AppendLog("INFO", msg);
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_SampleLoadFailed", ex.Message));
            }
        }
    }
}
