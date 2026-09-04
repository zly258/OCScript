using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.IO;
using System.Text;

namespace ModelScript.Infrastructure.Helpers
{
    /// <summary>
    /// Helper class for reading and writing ModelScript JSON project files.
    /// </summary>
    public static class ScriptHelper
    {
        public static void SaveToJson(ScriptInfo script)
        {
            if (script == null)
                throw new ArgumentNullException(nameof(script));

            string path = Path.Combine(ScriptStoragePaths.GetScriptLibraryPath(), script.Id + ScriptStoragePaths.ScriptExtension);
            string json = ScriptJsonSerializer.Serialize(script);
            string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(true));
                File.Move(temporaryPath, path, true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }

            script.Location = Path.GetDirectoryName(path);
        }

        public static ScriptInfo ReadFromJson(string path) => ReadFromJson(path, out _);

        public static ScriptInfo ReadFromJson(string path, out string errorMessage)
        {
            errorMessage = null;
            try
            {
                if (!File.Exists(path))
                {
                    errorMessage = ModelScript.Localization.LanguageManager.Instance.GetString("Error_FileNotFound");
                    return null;
                }

                string json = File.ReadAllText(path, Encoding.UTF8);
                ScriptInfo script = ScriptJsonSerializer.Deserialize(json);
                script.Location = Path.GetDirectoryName(path);
                return script;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return null;
            }
        }
    }
}
