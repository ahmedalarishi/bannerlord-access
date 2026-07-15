namespace BannerlordAccess.Abstractions
{
    public enum LogLevel
    {
        Debug,
        Info,
        Warning,
        Error,
    }

    /// <summary>Log output target (file in production, in-memory list in tests).</summary>
    public interface ILogSink
    {
        void Write(LogLevel level, string message);
    }
}
