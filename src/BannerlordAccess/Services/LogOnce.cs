using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A memory of the lines already written, so that a line that would come again and again
    /// is written the first time its text comes (round 132; the log's warnings since round
    /// 115). A failure on every frame, or a diagnostic on every read, fills the log in minutes
    /// and pushes the session before out of it.
    ///
    /// The log keeps one for the whole session: <see cref="LogService.DebugOnce"/>,
    /// <see cref="LogService.InfoOnce"/>, <see cref="LogService.WarnOnce"/> and
    /// <see cref="LogService.ErrorOnce"/>. A class whose lines are once for a shorter time, a
    /// scene or one sweep, keeps one of its own and forgets it when that time is over. A later
    /// error with the same text is left out whatever its exception: the first one is in the log.
    ///
    /// Each level remembers apart, so that a flood of diagnostics never silences an error.
    /// Past a thousand different texts at one level, one line says so and the rest at that
    /// level are left out. Safe from any thread.
    /// </summary>
    public sealed class LogOnce
    {
        internal const int Limit = 1000;

        private readonly LogService _log;
        private readonly Dictionary<LogLevel, HashSet<string>> _written = new Dictionary<LogLevel, HashSet<string>>();

        public LogOnce(LogService log)
        {
            _log = log;
        }

        public void Debug(string message) => Write(LogLevel.Debug, message, null);

        public void Info(string message) => Write(LogLevel.Info, message, null);

        public void Warn(string message) => Write(LogLevel.Warning, message, null);

        public void Error(string message, Exception? exception = null) => Write(LogLevel.Error, message, exception);

        /// <summary>A new scene, sweep or opening begins: every line may be written once more.</summary>
        public void Forget()
        {
            lock (_written)
            {
                _written.Clear();
            }
        }

        private void Write(LogLevel level, string message, Exception? exception)
        {
            bool full;
            lock (_written)
            {
                if (!_written.TryGetValue(level, out HashSet<string>? texts))
                {
                    texts = new HashSet<string>(StringComparer.Ordinal);
                    _written[level] = texts;
                }

                if (texts.Count > Limit || !texts.Add(message))
                {
                    return;
                }

                full = texts.Count > Limit;
            }

            if (full)
            {
                message = $"More than {Limit} different {Plural(level)} were written once each; the rest are left out.";
                exception = null;
            }

            switch (level)
            {
                case LogLevel.Debug:
                    _log.Debug(message);
                    break;
                case LogLevel.Info:
                    _log.Info(message);
                    break;
                case LogLevel.Warning:
                    _log.Warn(message);
                    break;
                default:
                    _log.Error(message, exception);
                    break;
            }
        }

        private static string Plural(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Debug:
                    return "debug lines";
                case LogLevel.Info:
                    return "information lines";
                case LogLevel.Warning:
                    return "warnings";
                default:
                    return "errors";
            }
        }
    }
}
