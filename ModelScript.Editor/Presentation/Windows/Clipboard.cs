using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ModelScript.Presentation.Windows
{
    /// <summary>
    /// Resilient STA clipboard facade for editor commands. Windows can temporarily lock the
    /// clipboard while another process owns it; short bounded retries avoid surfacing that
    /// transient condition as a fatal UI exception.
    /// </summary>
    internal static class Clipboard
    {
        private const int ClipboardCannotOpen = unchecked((int)0x800401D0);

        public static void SetText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    System.Windows.Clipboard.SetDataObject(text, true);
                    return;
                }
                catch (ExternalException ex) when (ex.HResult == ClipboardCannotOpen)
                {
                    if (attempt == 4)
                        return;
                    Thread.Sleep(30 * (attempt + 1));
                }
            }
        }
    }
}
