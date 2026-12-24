using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Central log wrapper. Every catch block in the mod logs through this — never bare
    /// Debug output, and logging itself must never take the game down.
    /// </summary>
    public sealed class LogService
    {
        private readonly ILogSink _sink;
        private readonly LogOnce _once;

        public LogService(ILogSink sink)
        {
            _sink = sink;
            _once = new LogOnce(this);
        }

        public void Debug(string message) => Write(LogLevel.Debug, message);

        public void Info(string message) => Write(LogLevel.Info, message);

        public void Warn(string message) => Write(LogLevel.Warning, message);

        /// <summary>
        /// A diagnostic that can come again and again, written the first time its text comes
        /// in this session (round 132). <see cref="LogOnce"/> says how.
        /// </summary>
        public void DebugOnce(string message) => _once.Debug(message);

        /// <summary>
        /// A line about what the mod does, in a place it passes again and again, written the
        /// first time its text comes in this session (round 169). <see cref="LogOnce"/> says how.
        /// </summary>
        public void InfoOnce(string message) => _once.Info(message);

        /// <summary>
        /// A warning that can come again and again, written the first time its text comes in
        /// this session (round 115). One written on every read of a screen fills the log in
        /// minutes and pushes the session before out of it. <see cref="LogOnce"/> says how.
        /// </summary>
        public void WarnOnce(string message) => _once.Warn(message);

        /// <summary>
        /// A failure that can come again and again, on every frame, written with its exception
        /// the first time its text comes in this session (round 132). <see cref="LogOnce"/> says how.
        /// </summary>
        public void ErrorOnce(string message, Exception? exception = null) => _once.Error(message, exception);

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
