using System;
using System.Diagnostics;

namespace NppOmniMark.Core.Diagnostics
{
    /// <summary>
    /// Minimal, dependency-free diagnostic sink. Messages are routed through <see cref="Trace"/>,
    /// which forwards them to <c>OutputDebugString</c> via the default trace listener, so they can be
    /// inspected with Sysinternals DebugView or an attached debugger without touching the file system.
    /// </summary>
    public static class PluginLog
    {
        private const string Prefix = "[NppOmniMark] ";

        /// <summary>Writes an informational message.</summary>
        /// <param name="message">The message to write.</param>
        public static void Info(string message)
        {
            Trace.WriteLine(Prefix + message);
        }

        /// <summary>Writes a warning message.</summary>
        /// <param name="message">The message to write.</param>
        public static void Warn(string message)
        {
            Trace.WriteLine(Prefix + "WARN: " + message);
        }

        /// <summary>Writes an error message together with the full exception details.</summary>
        /// <param name="context">A short description of the operation that failed.</param>
        /// <param name="exception">The exception that was caught.</param>
        public static void Error(string context, Exception exception)
        {
            Trace.WriteLine(Prefix + "ERROR in " + context + ": " + (exception == null ? "<null>" : exception.ToString()));
        }
    }
}
