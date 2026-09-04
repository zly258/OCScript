using System;
using System.IO;

namespace ModelScript.Infrastructure.Helpers
{
    /// <summary>
    /// ModelScript current data directories. Project files live under "Documents/ModelScript/Models"; cache lives under LocalAppData.
    /// </summary>
    public static class ScriptStoragePaths
    {
        public const string ModelFolderName = "Models";
        public const string ScriptExtension = ".json";

        public static string GetScriptLibraryPath()
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return EnsureDirectory(Path.Combine(documents, "ModelScript", ModelFolderName));
        }

        public static string GetCachePath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return EnsureDirectory(Path.Combine(localAppData, "ModelScript", "Cache"));
        }

        public static string GetTrashPath() => EnsureDirectory(Path.Combine(GetCachePath(), "Trash"));

        private static string EnsureDirectory(string path)
        {
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
