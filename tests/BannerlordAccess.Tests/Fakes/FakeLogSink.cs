using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    public sealed class FakeLogSink : ILogSink
    {
        public readonly List<(LogLevel Level, string Message)> Entries = new List<(LogLevel, string)>();

        public void Write(LogLevel level, string message)
        {
            Entries.Add((level, message));
        }
    }
}
