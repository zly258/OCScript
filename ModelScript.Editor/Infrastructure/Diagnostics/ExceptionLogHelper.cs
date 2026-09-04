using System;
using System.Diagnostics;

namespace ModelScript.Infrastructure.Diagnostics
{
    /// <summary>
    /// Unified tracing entry point for non-breaking exceptions.
    /// </summary>
    /// <remarks>
    /// This tool only writes to the debug output; it does not show dialogs or interrupt the business flow. It is used for failure-tolerant paths such as icon loading, property reflection, and resource reading, avoiding empty catch blocks.
    /// </remarks>
    public static class ExceptionLogHelper
    {
        /// <summary>
        /// Records non-critical exceptions, mainly for development debugging and on-site troubleshooting.
        /// </summary>
        /// <param name="source">Name of the module or operation where the exception occurred.</param>
        /// <param name="exception">The captured exception.</param>
        public static void TraceIgnoredException(string source, Exception exception)
        {
            if (exception == null)
                return;

            Debug.WriteLine("[ModelScript][Ignored] " + source + ": " + exception);
        }
    }
}

