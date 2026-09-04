using Microsoft.Win32;
using ModelScript.Application.Runtime;
using ModelScript.Application.Services;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.Collections.Generic;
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
            if (!ConfirmSaveIfDirty())
                return;

            try
            {
                ScriptInfo sample = _session.Samples.InstallSample(AppContext.BaseDirectory, fileName, _session.Validator, culture);
                _scriptTreeEditService.AddOrSelectScript(TvScripts, sample);
                AppendLog("INFO", T("Log_SampleAdded", sample.Name));
            }
            catch (FileNotFoundException)
            {
                LogWarning(T("Log_SampleMissing", fileName));
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_SampleLoadFailed", ex.Message));
            }
        }

        private void InstallAllSamples(string culture)
        {
            if (!ConfirmSaveIfDirty())
                return;

            try
            {
                IReadOnlyList<ScriptInfo> installed = _session.Samples.InstallAllSamples(AppContext.BaseDirectory, culture, _session.Validator);
                foreach (ScriptInfo sample in installed)
                {
                    _scriptTreeEditService.AddOrSelectScript(TvScripts, sample);
                }

                string msg = culture == "en-US"
                    ? $"Successfully loaded {installed.Count} English samples."
                    : $"成功载入 {installed.Count} 个中文案例。";
                AppendLog("INFO", msg);
            }
            catch (Exception ex)
            {
                AppendLog("ERROR", T("Log_SampleLoadFailed", ex.Message));
            }
        }
    }
}
