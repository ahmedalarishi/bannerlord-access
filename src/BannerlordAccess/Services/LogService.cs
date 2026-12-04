using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Central log wrapper. Every catch block in the mod logs through this — never bare
    /// Debug output, and logging itself must never take the game down.
    /// </summary>
    public sealed class LogService
    {
        private const int OnceLimit = 1000;

        private readonly ILogSink _sink;
        private readonly HashSet<string> _writtenOnce = new HashSet<string>(StringComparer.Ordinal);

        public LogService(ILogSink sink)
        {
            _sink = sink;
        }

        public void Debug(string message) => Write(LogLevel.Debug, message);

        public void Info(string message) => Write(LogLevel.Info, message);

        public void Warn(string message) => Write(LogLevel.Warning, message);

        /// <summary>
        /// A warning that can come again and again, written the first time its text comes
        /// (round 115). One written on every read of a screen fills the log in minutes and
        /// pushes the session before out of it. Past a thousand different texts, one line
        /// says so and the rest are left out.
        /// </summary>
        public void WarnOnce(string message)
        {
            bool full;
            lock (_writtenOnce)
            {
                if (_writtenOnce.Count > OnceLimit || !_writtenOnce.Add(message))
                {
                    return;
                }

                full = _writtenOnce.Count > OnceLimit;
            }

            Write(LogLevel.Warning, full
                ? $"More than {OnceLimit} different warnings were written once each; the rest are left out."
                : message);
        }

        public void Error(string message, Exception? exception = null)
        {
            Write(LogLevel.Error, exception == null ? message : message + Environment.NewLine + exception);
        }

        private void Write(LogLevel level, string message)
        {
            try
            {
                _sink.Write(level, message);
            }
            catch
            {
                // A broken log sink must never crash the game; there is nowhere left to report it.
            }
        }
    }
}
