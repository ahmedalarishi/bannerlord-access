using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class SpeechControllerTests
    {
        private readonly FakeSpeechProvider _provider = new FakeSpeechProvider();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();

        private SpeechController CreateController()
        {
            var controller = new SpeechController(_provider, _clock, new LogService(_log));
            controller.Initialize();
            return controller;
        }

        /// <summary>Ten characters: a second at the slow voice that the end of a line is reckoned with.</summary>
        private const string OneSecond = "0123456789";

        private void After(double seconds) => _clock.Advance(TimeSpan.FromSeconds(seconds));

        private bool TheLastCutIn => _provider.Spoken.Last().Interrupt;

        /// <summary>
        /// Round 158, the owner's word: an enemy that comes into sight is said at once. It cuts off
        /// the game's message log, never the answer to a key.
        /// </summary>
        [Fact]
        public void AWarning_CutsOffTheMessageLog()
        {
            var controller = CreateController();
            controller.Speak(OneSecond + OneSecond, AnnouncementPriority.Normal);
            controller.Speak(OneSecond, AnnouncementPriority.Normal);
            After(0.1);

            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);

            Assert.True(TheLastCutIn);
        }

        /// <summary>An answer to a key, a screen's line and a line said again are not cut off: a warning waits until they are over.</summary>
        [Theory]
        [InlineData(AnnouncementPriority.Interrupt)]
        [InlineData(AnnouncementPriority.High)]
        [InlineData(AnnouncementPriority.Again)]
        [InlineData(AnnouncementPriority.Warning)]
        public void AWarning_WaitsBehindEverythingElse_UntilItIsOver(AnnouncementPriority other)
        {
            var controller = CreateController();
            controller.Speak(OneSecond + OneSecond, other);
            After(1.9);
            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.False(TheLastCutIn);

            controller = CreateController();
            controller.Speak(OneSecond + OneSecond, other);
            After(2.1);
            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.True(TheLastCutIn);
        }

        /// <summary>What waits in the queue counts with what is before it: a screen's line behind one of the message log, and the other way round.</summary>
        [Fact]
        public void AWarning_ReckonsWithTheWholeQueue()
        {
            var controller = CreateController();
            controller.Speak(OneSecond + OneSecond, AnnouncementPriority.Normal);
            controller.Speak(OneSecond, AnnouncementPriority.High);
            After(2.9);
            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.False(TheLastCutIn);

            controller = CreateController();
            controller.Speak(OneSecond, AnnouncementPriority.Interrupt);
            controller.Speak(OneSecond + OneSecond, AnnouncementPriority.Normal);
            After(1.1);
            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.True(TheLastCutIn);
        }

        /// <summary>A key's answer empties the queue, and with it the time that was reckoned for it.</summary>
        [Fact]
        public void AnAnswer_EndsWhatWasBeingSaidBeforeIt()
        {
            var controller = CreateController();
            controller.Speak(string.Concat(Enumerable.Repeat(OneSecond, 30)), AnnouncementPriority.High);
            controller.Speak(OneSecond, AnnouncementPriority.Interrupt);
            After(1.1);

            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);

            Assert.True(TheLastCutIn);
        }

        /// <summary>The line of the last answer said again is an answer too, and a silenced one is over.</summary>
        [Fact]
        public void ARepeatedAnswerIsWaitedFor_AndASilencedOneIsNot()
        {
            var controller = CreateController();
            controller.Speak(OneSecond + OneSecond, AnnouncementPriority.Interrupt);
            After(1.9);
            controller.RepeatLast();
            After(1.9);
            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.False(TheLastCutIn);

            controller.Speak(OneSecond + OneSecond, AnnouncementPriority.Interrupt);
            controller.Stop();
            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.True(TheLastCutIn);
        }

        /// <summary>A line that did not reach the screen reader is waited for by none.</summary>
        [Fact]
        public void AnAnswerThatFailed_IsNotWaitedFor()
        {
            var controller = CreateController();
            _provider.ThrowOnSpeak = true;
            controller.Speak(OneSecond + OneSecond, AnnouncementPriority.Interrupt);
            _provider.ThrowOnSpeak = false;

            controller.Speak("Hostile Looters in sight.", AnnouncementPriority.Warning);

            Assert.True(TheLastCutIn);
        }

        [Fact]
        public void Speak_NormalPriority_DoesNotInterrupt()
        {
            var controller = CreateController();
            controller.Speak("Campaign", AnnouncementPriority.Normal);
            Assert.Single(_provider.Spoken);
            Assert.Equal(("Campaign", false), _provider.Spoken[0]);
        }

        [Fact]
        public void Speak_InterruptPriority_Interrupts()
        {
            var controller = CreateController();
            controller.Speak("Main menu", AnnouncementPriority.Interrupt);
            Assert.Equal(("Main menu", true), _provider.Spoken[0]);
        }

        [Fact]
        public void RepeatLast_SpeaksLastTextWithInterrupt()
        {
            var controller = CreateController();
            controller.Speak("Campaign", AnnouncementPriority.Normal);
            controller.RepeatLast();
            Assert.Equal(2, _provider.Spoken.Count);
            Assert.Equal(("Campaign", true), _provider.Spoken[1]);
        }

        [Fact]
        public void RepeatLast_WithNothingSpoken_DoesNothing()
        {
            var controller = CreateController();
            controller.RepeatLast();
            Assert.Empty(_provider.Spoken);
        }

        [Fact]
        public void Stop_SilencesProvider()
        {
            var controller = CreateController();
            controller.Stop();
            Assert.Equal(1, _provider.SilenceCalls);
        }

        [Fact]
        public void Speak_WhenProviderThrows_LogsAndDoesNotPropagate()
        {
            var controller = CreateController();
            _provider.ThrowOnSpeak = true;
            var exception = Record.Exception(() => controller.Speak("Campaign", AnnouncementPriority.Normal));
            Assert.Null(exception);
            Assert.Contains(_log.Entries, e => e.Level == BannerlordAccess.Abstractions.LogLevel.Error);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Speak_ThatTookLong_IsOneLineInTheLog_AlsoWhenItFailed(bool fails)
        {
            var clock = new FakeCostClock();
            _provider.WhileSpeaking = () => clock.Milliseconds += 245;
            _provider.ThrowOnSpeak = fails;
            var controller = new SpeechController(_provider, _clock, new LogService(_log), new OutputCost(clock.Read));
            controller.Initialize();

            controller.Speak("Campaign", AnnouncementPriority.Normal);
            controller.Speak("Campaign", AnnouncementPriority.Normal);

            Assert.Equal(
                (BannerlordAccess.Abstractions.LogLevel.Info, "Slow speech call: 245.0 ms. Garbage collections meanwhile: 0, of them full: 0."),
                Assert.Single(_log.Entries, e => e.Message.StartsWith("Slow", System.StringComparison.Ordinal)));
        }

        [Fact]
        public void Speak_BeforeSuccessfulInitialize_DoesNotCallProvider()
        {
            _provider.InitializeResult = false;
            var controller = new SpeechController(_provider, _clock, new LogService(_log));
            controller.Initialize();
            controller.Speak("Campaign", AnnouncementPriority.Normal);
            Assert.Empty(_provider.Spoken);
        }

        [Fact]
        public void FailedInitialize_IsLogged_NoSilentFailure()
        {
            _provider.InitializeResult = false;
            var controller = new SpeechController(_provider, _clock, new LogService(_log));
            controller.Initialize();
            Assert.Contains(_log.Entries, e => e.Level == BannerlordAccess.Abstractions.LogLevel.Error);
        }
    }
}
