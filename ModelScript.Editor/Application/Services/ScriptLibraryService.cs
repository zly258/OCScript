using ModelScript.Infrastructure.Helpers;
using ModelScript.Models.Results;
using ModelScript.Scripting.Models;
using ModelScript.Localization;
using System;
using System.IO;
using System.Linq;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Loads ModelScript documents from the local JSON model library.
    /// </summary>
    public sealed class ScriptLibraryService
    {
        private readonly ScriptValidator _validator;
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        public ScriptLibraryService(ScriptValidator validator)
        {
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        }

        public ScriptLoadResult LoadAll()
        {
            ScriptLoadResult result = new ScriptLoadResult();
            string libraryPath = ScriptStoragePaths.GetScriptLibraryPath();

            foreach (FileInfo file in new DirectoryInfo(libraryPath)
                .GetFiles("*" + ScriptStoragePaths.ScriptExtension)
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    ScriptInfo script = ScriptHelper.ReadFromJson(file.FullName, out string errorMessage);
                    if (script == null)
                    {
                        result.Errors.Add(new ScriptLoadError
                        {
                            FilePath = file.FullName,
                            Message = string.IsNullOrWhiteSpace(errorMessage) ? T("Library_EmptyRead") : errorMessage
                        });
                        continue;
                    }

                    ScriptModelContextService.Normalize(script);
                    ScriptValidationResult validation = _validator.ValidateForSave(script);
                    if (!validation.Success)
                    {
                        result.Errors.Add(new ScriptLoadError
                        {
                            FilePath = file.FullName,
                            Message = validation.GetMessage()
                        });
                        continue;
                    }

                    result.Scripts.Add(script);
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new ScriptLoadError
                    {
                        FilePath = file.FullName,
                        Message = ex.Message,
                        Exception = ex
                    });
                }
            }

            return result;
        }
    }
}
