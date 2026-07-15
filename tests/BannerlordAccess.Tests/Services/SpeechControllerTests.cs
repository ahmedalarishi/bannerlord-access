using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class SpeechControllerTests
    {
        private readonly FakeSpeechProvider _provider = new FakeSpeechProvider();
        private readonly FakeLogSink _log = new FakeLogSink();

        private SpeechController CreateController()
        {
            var controller = new SpeechController(_provider, new LogService(_log));
            controller.Initialize();
            return controller;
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

        [Fact]
        public void Speak_BeforeSuccessfulInitialize_DoesNotCallProvider()
        {
            _provider.InitializeResult = false;
            var controller = new SpeechController(_provider, new LogService(_log));
            controller.Initialize();
            controller.Speak("Campaign", AnnouncementPriority.Normal);
            Assert.Empty(_provider.Spoken);
        }

        [Fact]
        public void FailedInitialize_IsLogged_NoSilentFailure()
        {
            _provider.InitializeResult = false;
            var controller = new SpeechController(_provider, new LogService(_log));
            controller.Initialize();
            Assert.Contains(_log.Entries, e => e.Level == BannerlordAccess.Abstractions.LogLevel.Error);
        }
    }
}
