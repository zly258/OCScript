using OcctNet;
using System;
using System.IO;

namespace ModelScript.Occt
{
    public static class OcctRuntimeBootstrap
    {
        private const string RuntimeDirectoryName = "runtime";

        /// <summary>
        /// Configures the Bridge before any OCCT native object or viewport is created.
        /// Published packages keep native Bridge/OCCT dependencies under runtime/ while
        /// normal development builds may still keep them beside the application.
        /// </summary>
        public static void Configure()
        {
            ConfigureNativeRuntimeSearchPath();
            OcctRuntime.Configure();
        }

        private static void ConfigureNativeRuntimeSearchPath()
        {
            string runtimeDirectory = Path.Combine(AppContext.BaseDirectory, RuntimeDirectoryName);
            if (!Directory.Exists(runtimeDirectory))
                return;

            string currentPath = Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Process) ?? string.Empty;
            string normalizedRuntimeDirectory = NormalizePath(runtimeDirectory);
            foreach (string entry in currentPath.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (string.Equals(NormalizePath(entry), normalizedRuntimeDirectory, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            string updatedPath = string.IsNullOrWhiteSpace(currentPath)
                ? runtimeDirectory
                : runtimeDirectory + Path.PathSeparator + currentPath;
            Environment.SetEnvironmentVariable("PATH", updatedPath, EnvironmentVariableTarget.Process);
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            string normalized = path.Trim().Trim('"');
            return normalized.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
    }
}
