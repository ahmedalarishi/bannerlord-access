using System;
using System.IO;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Appends to BannerlordAccess.log in the folder that <see cref="LogFolder"/> names.
    /// A fresh file for each session; the one before is kept beside it. Every line is handed
    /// to Windows before the call returns. So a crash of the game eats no line; a power cut
    /// or a drive that drops out still can. Never throws outward.
    ///
    /// A line that was slow is followed by one that says so (round 121), and the session's
    /// last line counts the lines that kept the game waiting (round 124).
    /// </summary>
    public sealed class FileLogSink : ILogSink, IDisposable
    {
        internal const string FileName = "BannerlordAccess.log";
        internal const string PreviousFileName = "BannerlordAccess.prev.log";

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
            return TryCreate(logDirectory, cost, out _);
        }

        /// <summary>The log in this folder, or null with the reason why the folder cannot hold one.</summary>
        public static FileLogSink? TryCreate(string logDirectory, OutputCost? cost, out string? failure)
        {
            try
            {
                Directory.CreateDirectory(logDirectory);
                string logPath = Path.Combine(logDirectory, FileName);
                try
                {
                    // Keep exactly one previous session's log: field findings often span
                    // two sessions, and the fresh-file-per-session policy was eating the
                    // first one.
                    if (File.Exists(logPath))
                    {
                        string previousPath = Path.Combine(logDirectory, PreviousFileName);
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
                failure = null;
                return new FileLogSink(new StreamWriter(stream) { AutoFlush = true }, cost);
            }
            catch (Exception exception)
            {
                // The caller tries the next folder and writes this reason into the log it gets.
                failure = exception.GetType().Name + ": " + exception.Message;
                return null;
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
