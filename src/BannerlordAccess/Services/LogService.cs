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

        public LogService(ILogSink sink)
        {
            _sink = sink;
        }

        public void Debug(string message) => Write(LogLevel.Debug, message);

        public void Info(string message) => Write(LogLevel.Info, message);

        public void Warn(string message) => Write(LogLevel.Warning, message);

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
