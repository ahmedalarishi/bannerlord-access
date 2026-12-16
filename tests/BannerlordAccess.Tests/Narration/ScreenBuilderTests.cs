using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The base of a hand-built screen's tests (round 116): the builder may write no warning
    /// and no error. A builder that reads a name its fake lacks warns and goes on with a
    /// default, and a default can read the same as the fake's value would; so the test fails
    /// on the warning itself. With the fakes held to the game by the contract test, every name
    /// the builder reads is then one the game has. The builder's own debug lines are allowed.
    /// It also reads a built list for the tests, row by row.
    /// </summary>
    public abstract class ScreenBuilderTests : IDisposable
    {
        private readonly FakeLogSink _sink = new FakeLogSink();

        protected ScreenBuilderTests()
        {
            Log = new LogService(_sink);
        }

        protected LogService Log { get; }

        /// <summary>Every row of a list, as the list gives it.</summary>
        protected static string[] Rows(ListSource source) =>
            Enumerable.Range(0, source.Count()).Select(source.TextAt).ToArray();

        /// <summary>Every row of a list as speech gets it: the game's markup and tokens are taken out.</summary>
        protected static string[] Spoken(ListSource source) => Rows(source).Select(TextSanitizer.Sanitize).ToArray();

        /// <summary>The marks of every row of a list.</summary>
        protected static RowMarks[] Marks(ListSource source) =>
            Enumerable.Range(0, source.Count()).Select(index => source.MarksAt!(index)).ToArray();

        /// <summary>
        /// The cursor follows its row by the row's identity (PanelRow.Identity). Where one row
        /// of a list has one, every row has, the headings and the buttons too, and no two may be
        /// taken for each other: a row without one is told by its place alone.
        /// </summary>
        protected static void AssertEveryRowHasAnIdentityOfItsOwn(ListSource source)
        {
            object?[] identities = source.Identities!()!.ToArray();
            Assert.Equal(source.Count(), identities.Length);
            Assert.DoesNotContain(null, identities);
            Assert.Equal(identities.Length, identities.Distinct().Count());
        }

        /// <summary>
        /// The warnings the builder wrote so far, taken out of the log, for a test whose case is
        /// one the builder has to warn about. A warning left in the log still fails the test.
        /// </summary>
        protected string[] TakeWarnings()
        {
            string[] warnings = _sink.Entries
                .Where(entry => entry.Level == LogLevel.Warning)
                .Select(entry => entry.Message)
                .ToArray();
            _sink.Entries.RemoveAll(entry => entry.Level == LogLevel.Warning);
            return warnings;
        }

        public void Dispose()
        {
            Problems.AssertNone(_sink.Entries
                .Where(entry => entry.Level >= LogLevel.Warning)
                .Select(entry => $"The builder wrote to the log: {entry.Level}, {entry.Message}"));
            GC.SuppressFinalize(this);
        }
    }
}
