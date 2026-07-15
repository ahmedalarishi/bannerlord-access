using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class ScreenReaderServiceTests
    {
        private readonly FakeSpeechProvider _provider = new FakeSpeechProvider();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();

        private ScreenReaderService CreateService()
        {
            var logService = new LogService(_log);
            var controller = new SpeechController(_provider, logService);
            controller.Initialize();
            var scheduler = new NarrationScheduler(_clock, TimeSpan.FromMilliseconds(500));
            return new ScreenReaderService(controller, scheduler, logService);
        }

        [Fact]
        public void Announce_SanitizesBeforeSpeaking()
        {
            var service = CreateService();
            service.Announce("<span>Campaign</span>");
            Assert.Equal("Campaign", _provider.Spoken[0].Text);
        }

        [Fact]
        public void Announce_TextThatSanitizesToEmpty_IsNotSpoken()
        {
            var service = CreateService();
            service.Announce("<img src=\"divider\"/>");
            Assert.Empty(_provider.Spoken);
        }

        [Fact]
        public void Announce_DuplicateWithinWindow_SpeaksOnce()
        {
            var service = CreateService();
            service.Announce("Campaign");
            service.Announce("Campaign");
            Assert.Single(_provider.Spoken);
        }

        [Fact]
        public void Announce_DedupComparesSanitizedText()
        {
            var service = CreateService();
            service.Announce("Campaign");
            service.Announce("<b>Campaign</b>");
            Assert.Single(_provider.Spoken);
        }
    }
}
