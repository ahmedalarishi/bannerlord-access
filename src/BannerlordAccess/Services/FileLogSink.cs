using System;
using System.IO;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Appends to Logs/BannerlordAccess.log under the deployed module folder. Fresh file per
    /// session, flushed per line so a crash never eats the evidence. Never throws outward.
    /// A line that was slow is followed by one that says so (round 121), and the session's
    /// last line counts the lines that kept the game waiting (round 124).
    /// </summary>
    public sealed class FileLogSink : ILogSink, IDisposable
    {
        private readonly TextWriter _writer;
        private readonly OutputCost _cost;
        private readonly object _gate = new object();
        private bool _closed;

        internal FileLogSink(TextWriter writer, OutputCost? cost = null)
        {
            _writer = writer;
            _cost = cost ?? new OutputCost();
        }

        public static FileLogSink? TryCreate(string logDirectory, OutputCost? cost = null)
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
                return new FileLogSink(new StreamWriter(stream) { AutoFlush = true }, cost);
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
                ClockReading asked = _cost.Now();
                lock (_gate)
                {
                    ClockReading begun = _cost.Now();
                    string line = Line(level, message);
                    ClockReading made = _cost.Now();
                    _writer.WriteLine(line);
                    string? slow = _cost.LogWritten(asked, begun, made, _cost.Now());
                    if (slow != null)
                    {
                        // Not timed itself: a line about a slow line must not bring on the next one.
                        _writer.WriteLine(Line(LogLevel.Info, slow));
                    }
                }
            }
            catch
            {
                // Nowhere left to report a failing log write.
            }
        }

        private static string Line(LogLevel level, string message)
        {
            return $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level,-7}] {message}";
        }

        public void Dispose()
        {
            try
            {
                lock (_gate)
                {
                    if (_closed)
                    {
                        return;
                    }

                    _closed = true;
                    try
                    {
                        _writer.WriteLine(Line(LogLevel.Info, _cost.DescribeSession()));
                    }
                    finally
                    {
                        _writer.Dispose();
                    }
                }
            }
            catch
            {
                // Nowhere left to report a log that will not close.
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
