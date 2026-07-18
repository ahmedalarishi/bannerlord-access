using System;
using System.IO;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Appends to Logs/BannerlordAccess.log under the deployed module folder. Fresh file per
    /// session, flushed per line so a crash never eats the evidence. Never throws outward.
    /// </summary>
    public sealed class FileLogSink : ILogSink, IDisposable
    {
        private readonly StreamWriter _writer;
        private readonly object _gate = new object();

        private FileLogSink(StreamWriter writer)
        {
            _writer = writer;
        }

        public static FileLogSink? TryCreate(string logDirectory)
        {
            try
            {
                Directory.CreateDirectory(logDirectory);
                string logPath = Path.Combine(logDirectory, "BannerlordAccess.log");
                try
                {
                    // Keep exactly one previous session's log: field findings often span
                    // two sessions, and the fresh-file-per-session policy was eating the
                    // first one.
                    if (File.Exists(logPath))
                    {
                        string previousPath = Path.Combine(logDirectory, "BannerlordAccess.prev.log");
                        File.Delete(previousPath);
                        File.Move(logPath, previousPath);
                    }
                }
                catch
                {
                    // Rotation is best effort; a locked previous log must not block logging.
                }

                var stream = new FileStream(
                    logPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.Read);
                return new FileLogSink(new StreamWriter(stream) { AutoFlush = true });
            }
            catch
            {
                return null; // Caller falls back to a null sink; a broken log path must not block the mod.
            }
        }

        public void Write(LogLevel level, string message)
        {
            try
            {
                lock (_gate)
                {
                    _writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level,-7}] {message}");
                }
            }
            catch
            {
                // Nowhere left to report a failing log write.
            }
        }

        public void Dispose()
        {
            try
            {
                lock (_gate)
                {
                    _writer.Dispose();
                }
            }
            catch
            {
            }
        }
    }

    /// <summary>Fallback sink when the log file cannot be created.</summary>
    public sealed class NullLogSink : ILogSink
    {
        public void Write(LogLevel level, string message)
        {
        }
    }
}
