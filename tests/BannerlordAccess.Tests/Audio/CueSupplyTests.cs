using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// A sound system's own supply of cue sounds (round 125). The path beacon and the
    /// sweep each had this in code of their own: which cues the system plays; having them
    /// made away from the game's thread, once; staying silent until all of them are
    /// there; and taking a cue by the name a player or a settings file gave.
    ///
    /// These tests are about the making, so each has a bank of its own.
    /// </summary>
    public class CueSupplyTests
    {
        private const string Unmade = "The test's sounds could not be made; it stays silent.";

        private readonly FakeLogSink _logSink = new FakeLogSink();

        /// <summary>The making that was handed away, and has not run until a test runs it.</summary>
        private readonly List<Action> _handedAway = new List<Action>();

        private CueBank _bank = SharedCues.NothingMadeYet();

        private CueSupply Create(params string[] cues)
        {
            return new CueSupply(_bank, new LogService(_logSink), "the test", Unmade, cues, _handedAway.Add);
        }

        /// <summary>A bank that refuses every cue: so loud that none can be made without clipping.</summary>
        private static CueBank ABankThatRefusesEveryCue() => new CueBank(new CueCoding { LoudnessLkfs = 20 });

        // ---- the making ----------------------------------------------------------------------------

        [Fact]
        public void NothingIsMadeUntilItIsAskedFor()
        {
            CueSupply supply = Create(CueSounds.TickName, CueSounds.TockName);

            Assert.Empty(_handedAway);
            Assert.False(_bank.IsPrepared(CueSounds.TickName));
            Assert.False(supply.IsReady);
        }

        [Fact]
        public void TheCuesAreMadeAwayFromTheThreadThatAsks_AndUntilThenItIsNotReady()
        {
            CueSupply supply = Create(CueSounds.TickName, CueSounds.TockName);

            supply.Prepare();

            Assert.Single(_handedAway);
            Assert.False(_bank.IsPrepared(CueSounds.TickName));
            Assert.False(_bank.IsPrepared(CueSounds.TockName));
            Assert.False(supply.IsReady);

            _handedAway.Single()();

            Assert.True(_bank.IsPrepared(CueSounds.TickName));
            Assert.True(_bank.IsPrepared(CueSounds.TockName));
            Assert.True(supply.IsReady);
        }

        [Fact]
        public void AskedAgain_TheMakingIsNotHandedAwayASecondTime()
        {
            CueSupply supply = Create(CueSounds.TickName);

            supply.Prepare();
            supply.Prepare();
            _handedAway.Single()();
            supply.Prepare();

            Assert.Single(_handedAway);
        }

        [Fact]
        public void ItIsReadyOnlyWhenAllItsCuesAreThere_WhoeverMadeThem()
        {
            // One bank for the whole mod: a cue another system had made is there for this one too.
            CueSupply supply = Create(CueSounds.TickName, CueSounds.TockName);

            _bank.Prepare(CueSounds.TickName);
            Assert.False(supply.IsReady);

            _bank.Prepare(CueSounds.TockName);
            Assert.True(supply.IsReady);
        }

        [Fact]
        public void OtherCues_AreMadeAtTheNextAsking_AndUntilTheyAreThereItIsNotReady()
        {
            CueSupply supply = Create(CueSounds.TickName);
            supply.Prepare();
            _handedAway.Single()();
            Assert.True(supply.IsReady);

            supply.Use(CueSounds.TickName, CueSounds.TockName);

            Assert.Single(_handedAway); // choosing makes nothing
            Assert.False(supply.IsReady);

            supply.Prepare();
            Assert.Equal(2, _handedAway.Count);
            _handedAway[1]();

            Assert.True(_bank.IsPrepared(CueSounds.TockName));
            Assert.True(supply.IsReady);
        }

        [Fact]
        public void AMakingMakesTheCuesItWasAskedFor_NotTheOnesChosenSince()
        {
            CueSupply supply = Create(CueSounds.TickName);
            supply.Prepare();

            supply.Use(CueSounds.TockName);
            _handedAway.Single()();

            Assert.True(_bank.IsPrepared(CueSounds.TickName));
            Assert.False(_bank.IsPrepared(CueSounds.TockName));
            Assert.False(supply.IsReady);
        }

        [Fact]
        public void TheCuesItWasGivenAreItsOwn_ChangingTheListAfterwardsChangesNothing()
        {
            // The list goes to another thread with the making.
            string[] given = { CueSounds.TickName };
            CueSupply supply = Create(given);
            string[] chosen = { CueSounds.TickName };
            given[0] = CueSounds.TockName;
            _bank.Prepare(CueSounds.TickName);
            Assert.True(supply.IsReady);

            supply.Use(chosen);
            chosen[0] = CueSounds.TockName;

            Assert.True(supply.IsReady);
        }

        [Fact]
        public void CuesThatCannotBeMade_AreLoggedInTheSystemsOwnWords_AndItIsNeverReady()
        {
            _bank = ABankThatRefusesEveryCue();
            CueSupply supply = Create(CueSounds.TickName);
            supply.Prepare();

            _handedAway.Single()(); // nothing is thrown at whoever runs the making

            (LogLevel Level, string Message) entry = _logSink.Entries.Single();
            Assert.Equal(LogLevel.Error, entry.Level);
            Assert.StartsWith(Unmade + Environment.NewLine, entry.Message);
            Assert.Contains(CueSounds.TickName, entry.Message); // the refusal names the cue
            Assert.False(supply.IsReady);
        }

        [Fact]
        public void LeftToItself_TheMakingRunsOnAnotherThread()
        {
            // The line of a making that fails tells which thread it ran on.
            var sink = new ThreadNotingSink();
            var supply = new CueSupply(
                ABankThatRefusesEveryCue(), new LogService(sink), "the test", Unmade, new[] { CueSounds.TickName });

            supply.Prepare();

            // A bound for "never", as the suite's waits for another process have. 30 seconds ran out
            // once, on a machine that ran four other test runs beside this one (round 131).
            Assert.True(sink.Written.Wait(TimeSpan.FromSeconds(120)), "The making never ran.");
            Assert.NotEqual(Thread.CurrentThread.ManagedThreadId, sink.ThreadOfTheLine);
        }

        [Fact]
        public void WithoutItsBankItsLogItsNamesOrItsCues_ItCannotBeMade()
        {
            var log = new LogService(_logSink);
            string[] cues = { CueSounds.TickName };

            Assert.Equal("bank", Assert.Throws<ArgumentNullException>(() => new CueSupply(null!, log, "the test", Unmade, cues)).ParamName);
            Assert.Equal("log", Assert.Throws<ArgumentNullException>(() => new CueSupply(_bank, null!, "the test", Unmade, cues)).ParamName);
            Assert.Equal("owner", Assert.Throws<ArgumentNullException>(() => new CueSupply(_bank, log, null!, Unmade, cues)).ParamName);
            Assert.Equal("unmadeLine", Assert.Throws<ArgumentNullException>(() => new CueSupply(_bank, log, "the test", null!, cues)).ParamName);
            Assert.Equal("cues", Assert.Throws<ArgumentNullException>(() => new CueSupply(_bank, log, "the test", Unmade, null!)).ParamName);
            Assert.Equal("cues", Assert.Throws<ArgumentNullException>(() => Create(CueSounds.TickName).Use(null!)).ParamName);
        }

        // ---- a cue by its name ---------------------------------------------------------------------

        [Theory]
        [InlineData("Tock")]
        [InlineData("tock")]
        [InlineData("TOCK")]
        public void ANameIsKnownWhateverItsCase_AndComesBackAsTheModSpellsIt(string given)
        {
            CueSupply supply = Create(CueSounds.TickName);

            Assert.Equal(CueSounds.TockName, supply.Known(given, CueSounds.TickName, "behind"));
            Assert.Empty(_logSink.Entries);
        }

        [Theory]
        [InlineData("Gong", "'Gong' is no cue sound of the mod's; the test keeps Tick for on course.")]
        [InlineData("", "'' is no cue sound of the mod's; the test keeps Tick for on course.")]
        [InlineData(null, "'' is no cue sound of the mod's; the test keeps Tick for on course.")]
        public void ANameThatIsNoCueSound_IsNotTakenUp_WhatWasThereStays_AndTheLogSaysSo(string? given, string line)
        {
            CueSupply supply = Create(CueSounds.TickName);

            Assert.Equal(CueSounds.TickName, supply.Known(given, CueSounds.TickName, "on course"));

            (LogLevel Level, string Message) entry = _logSink.Entries.Single();
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(line, entry.Message);
        }

        /// <summary>A log that notes which thread wrote its first line, and signals that it came.</summary>
        private sealed class ThreadNotingSink : ILogSink
        {
            public readonly ManualResetEventSlim Written = new ManualResetEventSlim();

            public int ThreadOfTheLine;

            public void Write(LogLevel level, string message)
            {
                ThreadOfTheLine = Thread.CurrentThread.ManagedThreadId;
                Written.Set();
            }
        }
    }
}
