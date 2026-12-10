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
    ///
    /// Every line passes <see cref="PrivateFolders"/> on its way into the file (round 127): a
    /// path into a folder of the user's own is written by the folder's short name, so the
    /// file names no Windows account. The log that a session opens asks Windows for those
    /// folders itself; nobody has to hand them in, so nobody can leave them out.
    ///
    /// Before any other line the log says what a reader has to know of the log itself: that
    /// the log of the session before could not be kept, and that Windows did not name a
    /// folder of the user's own.
    /// </summary>
    public sealed class FileLogSink : ILogSink, IDisposable
    {
        internal const string FileName = "BannerlordAccess.log";
        internal const string PreviousFileName = "BannerlordAccess.prev.log";

        private readonly TextWriter _writer;
        private readonly OutputCost _cost;
        private readonly PrivateFolders _privateFolders;
        private readonly object _gate = new object();

        internal FileLogSink(TextWriter writer, OutputCost? cost = null, PrivateFolders? privateFolders = null)
        {
            _writer = writer;
            _cost = cost ?? new OutputCost();
            _privateFolders = privateFolders ?? PrivateFolders.None;
        }

        public static FileLogSink? TryCreate(string logDirectory, OutputCost? cost = null)
        {
            return TryCreate(logDirectory, cost, out _);
        }

        /// <summary>
        /// The log of a session in this folder, or null with the reason why the folder
        /// cannot hold one. It writes the folders of this computer's user short.
        /// </summary>
        public static FileLogSink? TryCreate(string logDirectory, OutputCost? cost, out string? failure)
        {
            return TryCreate(logDirectory, cost, PrivateFolders.OnThisComputer(), out failure);
        }

        /// <summary>The same, with the folders that it writes short handed in.</summary>
        internal static FileLogSink? TryCreate(string logDirectory, OutputCost? cost, PrivateFolders privateFolders, out string? failure)
        {
            try
            {
                Directory.CreateDirectory(logDirectory);
                string logPath = Path.Combine(logDirectory, FileName);
                string previousPath = Path.Combine(logDirectory, PreviousFileName);
                string? notKept = null;
                try
                {
                    // Keep exactly one previous session's log: field findings often span
                    // two sessions, and the fresh-file-per-session policy was eating the
                    // first one.
                    if (File.Exists(logPath))
                    {
                        File.Delete(previousPath);
                        File.Move(logPath, previousPath);
                    }
                }
                catch (Exception exception)
                {
                    // A log that another program holds must not block logging: the new log
                    // is written over the last one, and says so in its first line.
                    notKept = exception.GetType().Name + ": " + exception.Message;
                }

                var stream = new FileStream(
                    logPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.Read);
                failure = null;
                var sink = new FileLogSink(new StreamWriter(stream) { AutoFlush = true }, cost, privateFolders);
                if (notKept != null)
                {
                    // The file that still stands under the older name is not the session
                    // before this one, and a reader would take it for that.
                    sink.Write(
                        LogLevel.Warning,
                        "The log of the session before this one was not kept. "
                        + (File.Exists(previousPath) ? PreviousFileName + " is from an older session. " : string.Empty)
                        + "The reason: " + notKept);
                }

                foreach (string folder in privateFolders.Unknown)
                {
                    sink.Write(LogLevel.Warning, "Windows did not say where " + folder + " lies. A path into it stands in this log in full.");
                }

                return sink;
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

        /// <summary>A line as the file holds it. Every line is made here, so none goes into the file with a folder of the user's own in it.</summary>
        private string Line(LogLevel level, string message)
        {
            // The local time of day, not the mod's clock: a stamp for a person who reads the
            // log beside their own clock.
            return $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level,-7}] {_privateFolders.Shorten(message)}";
        }

        public void Dispose()
        {
            try
            {
                lock (_gate)
                {
                    try
                    {
                        // A log that was closed before refuses this line: the count stands once.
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
                // Nowhere left to report a log that will not close, or one that is closed again.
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
