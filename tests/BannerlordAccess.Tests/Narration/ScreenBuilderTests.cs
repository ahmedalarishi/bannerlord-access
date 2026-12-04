using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The base of a hand-built screen's tests (round 116): the builder may write no warning
    /// and no error. A builder that reads a name its fake lacks warns and goes on with a
    /// default, and a default can read the same as the fake's value would; so the test fails
    /// on the warning itself. With the fakes held to the game by the contract test, every name
    /// the builder reads is then one the game has. The builder's own debug lines are allowed.
    /// </summary>
    public abstract class ScreenBuilderTests : IDisposable
    {
        private readonly FakeLogSink _sink = new FakeLogSink();

        protected ScreenBuilderTests()
        {
            Log = new LogService(_sink);
        }

        protected LogService Log { get; }

        public void Dispose()
        {
            Problems.AssertNone(_sink.Entries
                .Where(entry => entry.Level >= LogLevel.Warning)
                .Select(entry => $"The builder wrote to the log: {entry.Level}, {entry.Message}"));
            GC.SuppressFinalize(this);
        }
    }
}
