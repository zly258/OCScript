using ModelScript.Infrastructure.Diagnostics;
using ModelScript.Localization;
using ModelScript.Occt;
using ModelScript.Presentation.Styles;
using ModelScript.Presentation.Windows;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;

namespace ModelScript.App
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            System.Windows.Forms.Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            System.Windows.Forms.Application.EnableVisualStyles();

            AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

            try
            {
                CultureInfo cultureFromArgs = ParseLanguageFromArgs(args);
                System.Windows.Application app = new System.Windows.Application();
                app.DispatcherUnhandledException += OnDispatcherUnhandledException;
                LanguageManager languageManager = LanguageManager.Instance;

                if (cultureFromArgs != null)
                    languageManager.SetLanguageFromCommandLine(cultureFromArgs);

                GlobalStyleService.EnsureLoaded();
                OcctRuntimeBootstrap.Configure();

                using (OcctScriptWorkspace workspace = new OcctScriptWorkspace())
                {
                    ModelEditorWindow window = new ModelEditorWindow(workspace);
                    window.SetPreviewContent(workspace.View);
                    app.Run(window);
                }
            }
            catch (Exception ex)
            {
                WriteCrashLog(ex, "Startup");
                const string fallbackTitle = "Startup Error";
                string errorDetail = GetStartupErrorDetail(ex);
                string message = "ModelScript failed to start:\r\n" + errorDetail;
                string title = fallbackTitle;

                if (System.Windows.Application.Current != null)
                {
                    try
                    {
                        LanguageManager languageManager = LanguageManager.Instance;
                        string localizedMessage = languageManager.GetString("Error_StartupMessage", errorDetail);
                        string localizedTitle = languageManager.GetString("Error_StartupTitle");
                        if (!string.Equals(localizedMessage, "Error_StartupMessage", StringComparison.Ordinal))
                            message = localizedMessage;
                        if (!string.Equals(localizedTitle, "Error_StartupTitle", StringComparison.Ordinal))
                            title = localizedTitle;
                    }
                    catch (Exception localizationException)
                    {
                        ExceptionLogHelper.TraceIgnoredException(nameof(Program) + ".StartupLocalization", localizationException);
                    }
                }

                System.Windows.MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string GetStartupErrorDetail(Exception exception)
        {
            if (exception == null)
                return "Unknown startup error.";

            Exception current = exception;
            while (current.InnerException != null)
                current = current.InnerException;

            return string.IsNullOrWhiteSpace(current.Message)
                ? exception.GetType().FullName ?? "Unknown startup error."
                : current.Message;
        }

        private static CultureInfo ParseLanguageFromArgs(string[] args)
        {
            if (args == null || args.Length == 0)
                return null;

            foreach (string arg in args)
            {
                if (arg.StartsWith("-lang:", StringComparison.OrdinalIgnoreCase)
                    || arg.StartsWith("--language:", StringComparison.OrdinalIgnoreCase)
                    || arg.StartsWith("/lang:", StringComparison.OrdinalIgnoreCase))
                {
                    string cultureName = arg.Substring(arg.IndexOf(':') + 1);
                    try
                    {
                        return CultureInfo.GetCultureInfo(cultureName);
                    }
                    catch (CultureNotFoundException ex)
                    {
                        ExceptionLogHelper.TraceIgnoredException(nameof(Program) + ".ParseLanguageFromArgs", ex);
                    }
                }
            }

            return null;
        }

        private static void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            ShowFatalError(e.Exception, "Error_UIErrorTitle", "UI Error");
            e.Handled = true;
            System.Windows.Application.Current?.Shutdown(-1);
        }

        private static void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = e.ExceptionObject as Exception
                ?? new InvalidOperationException("Non-Exception throwable: " + e.ExceptionObject);
            ShowFatalError(exception, "Error_FatalErrorTitle", "Fatal Error");
        }

        private static void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            e.SetObserved();
            ExceptionLogHelper.TraceIgnoredException(nameof(Program) + ".UnobservedTask", e.Exception);
        }

        private static void ShowFatalError(Exception exception, string titleResourceKey, string fallbackTitle)
        {
            string detail = GetStartupErrorDetail(exception);
            string title = fallbackTitle;
            try
            {
                string localizedTitle = LanguageManager.Instance.GetString(titleResourceKey);
                if (!string.IsNullOrWhiteSpace(localizedTitle)
                    && !string.Equals(localizedTitle, titleResourceKey, StringComparison.Ordinal))
                    title = localizedTitle;
            }
            catch (Exception localizationException)
            {
                ExceptionLogHelper.TraceIgnoredException(nameof(Program) + ".FatalLocalization", localizationException);
            }

            WriteCrashLog(exception, title);
            try
            {
                System.Windows.Forms.MessageBox.Show(detail, "ModelScript - " + title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
            }
        }

        private static void WriteCrashLog(Exception exception, string context)
        {
            try
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ModelScript",
                    "Logs");
                Directory.CreateDirectory(directory);
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("[" + DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture) + "] " + context);
                Exception current = exception;
                while (current != null)
                {
                    builder.AppendLine(current.GetType().FullName + ": " + current.Message);
                    builder.AppendLine(current.StackTrace);
                    current = current.InnerException;
                }
                builder.AppendLine(new string('-', 60));
                File.AppendAllText(Path.Combine(directory, "crash.log"), builder.ToString());
            }
            catch
            {
            }
        }
    }
}
